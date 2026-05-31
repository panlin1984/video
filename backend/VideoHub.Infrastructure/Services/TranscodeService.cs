using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VideoHub.Core.Entities;
using VideoHub.Core.Enums;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Infrastructure.Services;

public class TranscodeService : ITranscodeService
{
    private readonly AppDbContext _db;
    private readonly IStorageService _storage;
    private readonly TranscodeQueue _queue;
    private readonly ITranscodeProgressNotifier _notifier;
    private readonly string _ffmpegPath;
    private readonly ILogger<TranscodeService> _logger;
    private readonly ISettingsService? _settingsService;

    /// <summary>Dynamically checks if GPU hardware encoding should be used</summary>
    private bool UseHardwareEncoding
    {
        get
        {
            if (_settingsService == null) return false;
            try
            {
                var settings = _settingsService.GetTranscodeSettingsAsync().GetAwaiter().GetResult();
                if (settings.GpuMode.Equals("force-gpu", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (settings.GpuMode.Equals("force-cpu", StringComparison.OrdinalIgnoreCase))
                    return false;
                // "auto": try detection
                return DetectNvencSync();
            }
            catch
            {
                return DetectNvencSync();
            }
        }
    }

    private bool? _nvencAvailable;
    private bool DetectNvencSync()
    {
        if (_nvencAvailable.HasValue) return _nvencAvailable.Value;
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = _ffmpegPath,
                    Arguments = "-f lavfi -i color=c=black:s=256x144:d=0.5 -frames:v 5 -c:v h264_nvenc -f null -",
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            process.WaitForExit(10000);
            _nvencAvailable = process.ExitCode == 0;
        }
        catch
        {
            _nvencAvailable = false;
        }
        return _nvencAvailable.Value;
    }

    public TranscodeService(
        AppDbContext db,
        IStorageService storage,
        TranscodeQueue queue,
        ITranscodeProgressNotifier notifier,
        string ffmpegPath,
        ILogger<TranscodeService> logger,
        ISettingsService? settingsService = null)
    {
        _db = db;
        _storage = storage;
        _queue = queue;
        _notifier = notifier;
        _ffmpegPath = ffmpegPath;
        _logger = logger;
        _settingsService = settingsService;
    }

    public async Task EnqueueAsync(Guid videoId)
    {
        await _queue.EnqueueAsync(videoId);
    }

    public async Task<bool> TranscodeVideoAsync(Guid videoId, CancellationToken cancellationToken = default)
    {
        var video = await _db.Videos
            .Include(v => v.TranscodeTasks)
            .FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);

        if (video == null)
        {
            _logger.LogWarning("Video {VideoId} not found for transcoding", videoId);
            return false;
        }

        var encoder = UseHardwareEncoding ? "NVENC (GPU)" : "libx264 (CPU)";
        _logger.LogInformation("Starting transcode for video {VideoId} using {Encoder}", videoId, encoder);

        video.Status = VideoStatus.Transcoding;
        video.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        var hlsDir = _storage.GetHlsBasePath(videoId);
        Directory.CreateDirectory(hlsDir);

        // Get video info
        var videoInfo = await GetVideoInfoAsync(video.StoragePath);
        var availableQualities = GetAvailableQualities(videoInfo.Width, videoInfo.Height);

        // Create transcode tasks if not exist
        foreach (var quality in availableQualities)
        {
            if (!video.TranscodeTasks.Any(t => t.Quality == quality))
            {
                _db.TranscodeTasks.Add(new TranscodeTask
                {
                    VideoId = videoId,
                    Quality = quality,
                    Status = TranscodeTaskStatus.Pending
                });
            }
        }
        await _db.SaveChangesAsync(cancellationToken);

        // Get video duration
        var duration = await GetVideoDurationAsync(video.StoragePath);
        if (duration > 0)
        {
            video.Duration = (int)duration;
            await _db.SaveChangesAsync(cancellationToken);
        }

        // Generate thumbnail
        try { await GenerateThumbnailAsync(videoId); }
        catch (Exception ex) { _logger.LogError(ex, "Failed to generate thumbnail for video {VideoId}", videoId); }

        // HLS AES-128 encryption setup
        string? keyInfoFile = null;
        bool useEncryption = false;
        if (_settingsService != null)
        {
            try
            {
                var settings = _settingsService.GetTranscodeSettingsAsync().GetAwaiter().GetResult();
                useEncryption = settings.EnableEncryption;
            }
            catch { }
        }

        if (useEncryption)
        {
            var keyBytes = new byte[16];
            System.Security.Cryptography.RandomNumberGenerator.Fill(keyBytes);
            video.EncryptionKey = Convert.ToBase64String(keyBytes);

            var keyDir = Path.Combine(hlsDir, ".keys");
            Directory.CreateDirectory(keyDir);
            var keyFilePath = Path.Combine(keyDir, "key.bin");
            await File.WriteAllBytesAsync(keyFilePath, keyBytes, cancellationToken);

            keyInfoFile = Path.Combine(keyDir, "keyinfo.txt");
            await File.WriteAllTextAsync(keyInfoFile,
                $"/api/hls/key/{videoId}\n{keyFilePath.Replace("\\", "/")}\n", cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("AES-128 encryption enabled for video {VideoId}", videoId);
        }

        // Run FFmpeg transcoding
        bool success = false;
        try
        {
            success = await RunFfmpegAsync(video, hlsDir, availableQualities, duration, keyInfoFile, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "FFmpeg process failed for video {VideoId}", videoId);
            success = false;
        }

        if (success)
        {
            await GenerateMasterPlaylistAsync(videoId, hlsDir);

            video.Status = VideoStatus.Ready;
            video.HlsBasePath = hlsDir;
            video.UpdatedAt = DateTime.UtcNow;

            var tasks = await _db.TranscodeTasks.Where(t => t.VideoId == videoId).ToListAsync(cancellationToken);
            foreach (var task in tasks)
            {
                task.Status = TranscodeTaskStatus.Done;
                task.Progress = 100;
                task.CompletedAt = DateTime.UtcNow;
            }
        }
        else
        {
            video.Status = VideoStatus.Failed;
            video.UpdatedAt = DateTime.UtcNow;

            // Update TranscodeTasks to Failed status
            var failedTasks = await _db.TranscodeTasks
                .Where(t => t.VideoId == videoId && (t.Status == TranscodeTaskStatus.Running || t.Status == TranscodeTaskStatus.Pending))
                .ToListAsync(cancellationToken);
            foreach (var task in failedTasks)
            {
                task.Status = TranscodeTaskStatus.Failed;
                task.ErrorMessage = success ? null : "Transcoding failed";
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        // SignalR notification
        try
        {
            var status = success ? "Ready" : "Failed";
            await _notifier.NotifyCompletedAsync(videoId, status);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send transcode completion notification for video {VideoId}", videoId);
        }

        return success;
    }

    private async Task<bool> RunFfmpegAsync(Video video, string hlsDir, string[] qualities, double totalDuration, string? keyInfoFile, CancellationToken cancellationToken)
    {
        foreach (var quality in qualities)
        {
            Directory.CreateDirectory(Path.Combine(hlsDir, quality));
        }

        // Update tasks to running
        var tasks = await _db.TranscodeTasks
            .Where(t => t.VideoId == video.Id && qualities.Contains(t.Quality))
            .ToListAsync(cancellationToken);
        foreach (var t in tasks)
        {
            t.Status = TranscodeTaskStatus.Running;
            t.StartedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(cancellationToken);

        var args = BuildFfmpegArgs(video.StoragePath, hlsDir, qualities, keyInfoFile);
        _logger.LogInformation("FFmpeg args for {VideoId}: {Args}", video.Id, args);

        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = hlsDir
        };

        using var process = new Process { StartInfo = psi };
        process.Start();

        var progressRegex = new Regex(@"time=(\d+):(\d+):(\d+)");
        var lastReportedPercent = -1;

        var readTask = Task.Run(async () =>
        {
            while (!process.StandardError.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await process.StandardError.ReadLineAsync();
                if (line == null) continue;

                var match = progressRegex.Match(line);
                if (match.Success && totalDuration > 0)
                {
                    var h = int.Parse(match.Groups[1].Value);
                    var m = int.Parse(match.Groups[2].Value);
                    var s = int.Parse(match.Groups[3].Value);
                    var currentSec = h * 3600 + m * 60 + s;
                    var percent = Math.Min(99, (int)(currentSec / totalDuration * 100));

                    if (percent != lastReportedPercent)
                    {
                        lastReportedPercent = percent;
                        foreach (var quality in qualities)
                        {
                            try { await _notifier.NotifyProgressAsync(video.Id, quality, percent); } catch { }
                        }

                        if (percent % 10 == 0)
                        {
                            var dbTasks = _db.TranscodeTasks
                                .Where(t => t.VideoId == video.Id && qualities.Contains(t.Quality));
                            foreach (var dbTask in dbTasks)
                                dbTask.Progress = percent;
                            try { await _db.SaveChangesAsync(cancellationToken); } catch { }
                        }
                    }
                }
            }
        }, cancellationToken);

        await process.WaitForExitAsync(cancellationToken);
        try { await readTask; } catch { }

        return process.ExitCode == 0;
    }

    private string BuildFfmpegArgs(string inputPath, string hlsDir, string[] qualities, string? keyInfoFile = null)
    {
        var inputEscaped = inputPath.Replace("\\", "/");

        // Hardware accelerated input flags (CUDA decode)
        var hwInputFlags = UseHardwareEncoding ? "-hwaccel cuda -hwaccel_output_format cuda" : "";

        if (qualities.Length == 1)
        {
            var q = qualities[0];
            var (scale, bitrate, audioBitrate, encoder, extraFlags) = GetQualityParams(q);
            var segPath = $"{q}/seg%04d.ts";
            var playlistPath = $"{q}/playlist.m3u8";

            // For NVENC, use scale_cuda (CUDA-based scaling) instead of software scale
            var scaleFilter = UseHardwareEncoding ? $"scale_cuda={scale}" : $"scale={scale}";

            // Build encryption param if enabled
            var encParam = keyInfoFile != null
                ? $"-hls_key_info_file \"{keyInfoFile.Replace("\\", "/")}\""
                : "";

            return $"{hwInputFlags} -i \"{inputEscaped}\" -vf \"{scaleFilter}\" -c:v {encoder} {extraFlags} -b:v {bitrate} " +
                   $"-c:a aac -b:a {audioBitrate} -hls_time 6 -hls_playlist_type vod {encParam} " +
                   $"-hls_segment_filename \"{segPath}\" \"{playlistPath}\" -y";
        }

        // Multi-quality transcoding
        // For NVENC: decode once with CUDA, then use scale_npp for each quality
        // For CPU: decode once, split, then scale for each quality
        if (UseHardwareEncoding)
        {
            return BuildNvencMultiQualityArgs(inputEscaped, hlsDir, qualities, hwInputFlags, keyInfoFile);
        }

        // CPU: use filter_complex with split
        var splitCount = qualities.Length;
        var splitLabels = string.Join("", qualities.Select(q => $"[v{q}]"));
        var scaleFilters = string.Join(";", qualities.Select(q =>
        {
            var (scale, _, _, _, _) = GetQualityParams(q);
            return $"[v{q}]scale={scale}[s{q}]";
        }));

        var filterComplex = $"[v:0]split={splitCount}{splitLabels};{scaleFilters}";

        var encParamCpu = keyInfoFile != null
            ? $"-hls_key_info_file \"{keyInfoFile.Replace("\\", "/")}\""
            : "";

        var maps = string.Join(" ", qualities.Select(q =>
        {
            var (_, bitrate, audioBitrate, encoder, extraFlags) = GetQualityParams(q);
            var segPath = $"{q}/seg%04d.ts";
            var playlistPath = $"{q}/playlist.m3u8";
            return $"-map \"[s{q}]\" -map a:0? -c:v {encoder} {extraFlags} -b:v {bitrate} " +
                   $"-c:a aac -b:a {audioBitrate} -hls_time 6 -hls_playlist_type vod {encParamCpu} " +
                   $"-hls_segment_filename \"{segPath}\" \"{playlistPath}\"";
        }));

        return $"{hwInputFlags} -i \"{inputEscaped}\" -filter_complex \"{filterComplex}\" {maps} -y";
    }

    /// <summary>
    /// Build FFmpeg args for NVENC multi-quality transcoding.
    /// Uses hardware decode + scale_npp + multiple NVENC encoding sessions.
    /// </summary>
    private string BuildNvencMultiQualityArgs(string inputEscaped, string hlsDir, string[] qualities, string hwInputFlags, string? keyInfoFile = null)
    {
        // NVENC multi-quality: use multiple filter_complex chains with scale_npp
        var splitCount = qualities.Length;
        var splitLabels = string.Join("", qualities.Select(q => $"[v{q}]"));
        var scaleFilters = string.Join(";", qualities.Select(q =>
        {
            var (scale, _, _, _, _) = GetQualityParams(q);
            return $"[v{q}]scale_cuda={scale}[s{q}]";
        }));

        var filterComplex = $"[0:v]split={splitCount}{splitLabels};{scaleFilters}";

        var encParam = keyInfoFile != null
            ? $"-hls_key_info_file \"{keyInfoFile.Replace("\\", "/")}\""
            : "";

        var maps = string.Join(" ", qualities.Select(q =>
        {
            var (_, bitrate, audioBitrate, _, _) = GetQualityParams(q);
            var segPath = $"{q}/seg%04d.ts";
            var playlistPath = $"{q}/playlist.m3u8";
            return $"-map \"[s{q}]\" -map a:0? -c:v h264_nvenc -preset p4 -tune hq -rc vbr -cq 28 -b:v {bitrate} -maxrate {bitrate} " +
                   $"-c:a aac -b:a {audioBitrate} -hls_time 6 -hls_playlist_type vod {encParam} " +
                   $"-hls_segment_filename \"{segPath}\" \"{playlistPath}\"";
        }));

        return $"{hwInputFlags} -i \"{inputEscaped}\" -filter_complex \"{filterComplex}\" {maps} -y";
    }

    /// <summary>
    /// Get encoding parameters for a given quality level.
    /// Returns: (Scale, VideoBitrate, AudioBitrate, Encoder, ExtraFlags)
    /// </summary>
    private (string Scale, string VideoBitrate, string AudioBitrate, string Encoder, string ExtraFlags) GetQualityParams(string quality)
    {
        // Try reading from dynamic settings first
        if (_settingsService != null)
        {
            var settings = _settingsService.GetTranscodeSettingsAsync().GetAwaiter().GetResult();
            var q = settings.Qualities.FirstOrDefault(x => x.Quality == quality);
            if (q != null)
            {
                var scale = $"{q.Width}:{q.Height}";
                var vbitrate = $"{q.VideoBitrate}k";
                var abitrate = $"{q.AudioBitrate}k";
                if (UseHardwareEncoding)
                {
                    return (scale, vbitrate, abitrate, "h264_nvenc",
                        $"-preset p4 -tune hq -rc vbr -cq {q.GpuCq}");
                }
                else
                {
                    return (scale, vbitrate, abitrate, "libx264",
                        $"-preset fast -crf {q.CpuCrf}");
                }
            }
        }

        // Fallback: hardcoded defaults
        if (UseHardwareEncoding)
        {
            // NVENC parameters — use VBR with CQ (Constant Quality)
            return quality switch
            {
                "360p" => ("640:360",  "800k",  "96k",  "h264_nvenc", "-preset p4 -tune hq -rc vbr -cq 31"),
                "720p" => ("1280:720", "2500k", "128k", "h264_nvenc", "-preset p4 -tune hq -rc vbr -cq 28"),
                "1080p" => ("1920:1080","5000k", "192k", "h264_nvenc", "-preset p4 -tune hq -rc vbr -cq 26"),
                _ => ("640:360",  "800k",  "96k",  "h264_nvenc", "-preset p4 -tune hq -rc vbr -cq 31")
            };
        }

        // CPU (libx264) parameters
        return quality switch
        {
            "360p" => ("640:360",  "500k",  "96k",  "libx264", "-preset fast -crf 28"),
            "720p" => ("1280:720", "1500k", "128k", "libx264", "-preset fast -crf 23"),
            "1080p" => ("1920:1080","4000k", "192k", "libx264", "-preset fast -crf 20"),
            _ => ("640:360",  "500k",  "96k",  "libx264", "-preset fast -crf 28")
        };
    }

    private async Task GenerateMasterPlaylistAsync(Guid videoId, string hlsDir)
    {
        var lines = new List<string> { "#EXTM3U", "#EXT-X-VERSION:3", "" };

        var qualityInfo = new Dictionary<string, (int Bandwidth, int Width, int Height)>
        {
            ["360p"] = (700000, 640, 360),
            ["720p"] = (1800000, 1280, 720),
            ["1080p"] = (4500000, 1920, 1080),
        };

        foreach (var quality in new[] { "360p", "720p", "1080p" })
        {
            if (!File.Exists(Path.Combine(hlsDir, quality, "playlist.m3u8"))) continue;
            var (bw, w, h) = qualityInfo[quality];
            lines.Add($"#EXT-X-STREAM-INF:BANDWIDTH={bw},RESOLUTION={w}x{h},NAME=\"{quality}\"");
            lines.Add($"{quality}/playlist.m3u8");
            lines.Add("");
        }

        await File.WriteAllLinesAsync(Path.Combine(hlsDir, "master.m3u8"), lines);
    }

    public async Task GenerateThumbnailAsync(Guid videoId)
    {
        var video = await _db.Videos.FindAsync(videoId);
        if (video == null) return;

        var thumbnailPath = _storage.GetThumbnailPath(videoId);
        var inputEscaped = video.StoragePath.Replace("\\", "/");
        var thumbEscaped = thumbnailPath.Replace("\\", "/");

        // Use hardware decode for thumbnail if available
        var hwFlags = UseHardwareEncoding ? "-hwaccel cuda" : "";
        var args = $"{hwFlags} -ss 5 -i \"{inputEscaped}\" -vframes 1 -q:v 2 \"{thumbEscaped}\" -y";

        var psi = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process != null)
        {
            await process.WaitForExitAsync();
            if (process.ExitCode == 0)
            {
                video.ThumbnailPath = thumbnailPath;
                await _db.SaveChangesAsync();
            }
        }
    }

    public async Task RetryAsync(Guid videoId)
    {
        var video = await _db.Videos.Include(v => v.TranscodeTasks).FirstOrDefaultAsync(v => v.Id == videoId);
        if (video == null) return;

        video.Status = VideoStatus.Pending;
        foreach (var task in video.TranscodeTasks)
        {
            task.Status = TranscodeTaskStatus.Pending;
            task.Progress = 0;
            task.ErrorMessage = null;
            task.StartedAt = null;
            task.CompletedAt = null;
        }
        await _db.SaveChangesAsync();
        await _queue.EnqueueAsync(videoId);
    }

    private async Task<double> GetVideoDurationAsync(string inputPath)
    {
        try
        {
            var ffprobePath = _ffmpegPath.Replace("ffmpeg.exe", "ffprobe.exe");
            var psi = new ProcessStartInfo
            {
                FileName = ffprobePath,
                Arguments = $"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 \"{inputPath}\"",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process == null) return 0;
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (double.TryParse(output.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
                return d;
        }
        catch (Exception ex) { _logger.LogError(ex, "Failed to get duration for {Path}", inputPath); }
        return 0;
    }

    private async Task<(int Width, int Height)> GetVideoInfoAsync(string inputPath)
    {
        try
        {
            var ffprobePath = _ffmpegPath.Replace("ffmpeg.exe", "ffprobe.exe");
            var psi = new ProcessStartInfo
            {
                FileName = ffprobePath,
                Arguments = $"-v error -select_streams v:0 -show_entries stream=width,height -of csv=p=0 \"{inputPath}\"",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process == null) return (1920, 1080);
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            var parts = output.Trim().Split(',');
            if (parts.Length == 2 && int.TryParse(parts[0], out var w) && int.TryParse(parts[1], out var h))
                return (w, h);
        }
        catch { }
        return (1920, 1080);
    }

    /// <summary>
    /// Get available quality levels based on video resolution.
    /// Also respects the Enabled flag from dynamic settings.
    /// </summary>
    private string[] GetAvailableQualities(int width, int height)
    {
        var q = new List<string>();

        // Check settings for which qualities are enabled
        var qualitiesEnabled = new Dictionary<string, bool> { ["360p"] = true, ["720p"] = true, ["1080p"] = true };
        if (_settingsService != null)
        {
            try
            {
                var settings = _settingsService.GetTranscodeSettingsAsync().GetAwaiter().GetResult();
                foreach (var qs in settings.Qualities)
                {
                    qualitiesEnabled[qs.Quality] = qs.Enabled;
                }
            }
            catch { }
        }

        if (height >= 360 && qualitiesEnabled["360p"]) q.Add("360p");
        if (height >= 720 && qualitiesEnabled["720p"]) q.Add("720p");
        if (height >= 1080 && qualitiesEnabled["1080p"]) q.Add("1080p");
        if (q.Count == 0) q.Add("360p");
        return q.ToArray();
    }

    /// <summary>
    /// Detect if NVENC (NVIDIA hardware encoding) is available by running a test FFmpeg command.
    /// </summary>
    public static async Task<bool> DetectNvencAsync(string ffmpegPath, ILogger? logger = null)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                // Use 256x144 (larger than NVENC minimum) and encode a few frames
                Arguments = "-f lavfi -i color=c=black:s=256x144:d=0.5 -frames:v 5 -c:v h264_nvenc -f null -",
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                logger?.LogWarning("Failed to start FFmpeg process for NVENC detection");
                return false;
            }

            process.WaitForExit(10000);
            var success = process.ExitCode == 0;
            logger?.LogInformation("NVENC detection: {Result} (exit code {Code})", success ? "AVAILABLE" : "NOT AVAILABLE", process.ExitCode);
            return success;
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "NVENC detection failed");
            return false;
        }
    }
}
