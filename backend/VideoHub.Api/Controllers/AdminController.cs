using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoHub.Core.DTOs;
using VideoHub.Core.Entities;
using VideoHub.Core.Enums;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;
using VideoHub.Infrastructure.Services;

namespace VideoHub.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ISystemMonitor _systemMonitor;
    private readonly TranscodeQueue _transcodeQueue;
    private readonly ISettingsService _settingsService;
    private readonly IAuthService _authService;

    public AdminController(AppDbContext db, IConfiguration config, ISystemMonitor systemMonitor, 
        TranscodeQueue transcodeQueue, ISettingsService settingsService, IAuthService authService)
    {
        _db = db;
        _config = config;
        _systemMonitor = systemMonitor;
        _transcodeQueue = transcodeQueue;
        _settingsService = settingsService;
        _authService = authService;
    }

    /// <summary>
    /// Dashboard overview for video source/transcoding administration
    /// </summary>
    [HttpGet("dashboard-overview")]
    public async Task<ActionResult<DashboardOverview>> GetDashboardOverview()
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);

        var totalVideos = await _db.Videos.CountAsync();
        var readyVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Ready);
        var pendingVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Pending);
        var transcodingVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Transcoding);
        var failedVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Failed);

        var recent = new DashboardRecentCounts(
            Uploaded: await _db.Videos.CountAsync(v => v.CreatedAt >= cutoff),
            Completed: await _db.Videos.CountAsync(v => v.Status == VideoStatus.Ready && v.UpdatedAt >= cutoff),
            Failed: await _db.Videos.CountAsync(v => v.Status == VideoStatus.Failed && v.UpdatedAt >= cutoff)
        );

        var qualityStats = await _db.TranscodeTasks
            .Where(t => t.Status == TranscodeTaskStatus.Done)
            .GroupBy(t => t.Quality)
            .Select(g => new DashboardQualityStat(g.Key, g.Count()))
            .ToListAsync();

        qualityStats = new[] { "360p", "720p", "1080p" }
            .Select(q => qualityStats.FirstOrDefault(s => s.Quality == q) ?? new DashboardQualityStat(q, 0))
            .ToList();

        var readySources = await _db.Videos
            .Where(v => v.Status == VideoStatus.Ready)
            .Select(v => new { v.Id, v.HlsBasePath })
            .ToListAsync();

        var availableSources = readySources.Count(v =>
            !string.IsNullOrWhiteSpace(v.HlsBasePath) &&
            System.IO.File.Exists(Path.Combine(v.HlsBasePath, "master.m3u8")));

        var sourceHealth = new DashboardSourceHealth(
            ReadyTotal: readySources.Count,
            Available: availableSources,
            Abnormal: Math.Max(0, readySources.Count - availableSources)
        );

        var storagePath = _config["Storage:BasePath"] ?? "D:\\VideoStorage";
        var originalBytes = GetDirectorySize(Path.Combine(storagePath, "originals"));
        var hlsBytes = GetDirectorySize(Path.Combine(storagePath, "hls"));
        var thumbnailBytes = GetDirectorySize(Path.Combine(storagePath, "thumbnails"));
        var tempBytes = GetDirectorySize(Path.Combine(storagePath, "temp"));
        var storage = new DashboardStorageBreakdown(
            originalBytes,
            hlsBytes,
            thumbnailBytes,
            tempBytes,
            originalBytes + hlsBytes + thumbnailBytes + tempBytes
        );

        var recentFailed = await BuildVideoSummaryQuery(_db.Videos
            .Where(v => v.Status == VideoStatus.Failed)
            .OrderByDescending(v => v.UpdatedAt)
            .Take(8))
            .ToListAsync();

        var recentUploads = await BuildVideoSummaryQuery(_db.Videos
            .OrderByDescending(v => v.CreatedAt)
            .Take(8))
            .ToListAsync();

        var recentCompleted = await BuildVideoSummaryQuery(_db.Videos
            .Where(v => v.Status == VideoStatus.Ready)
            .OrderByDescending(v => v.UpdatedAt)
            .Take(8))
            .ToListAsync();

        var categoryStats = (await _db.Categories
            .Select(c => new { c.Id, c.Name, VideoCount = c.Videos.Count })
            .ToListAsync())
            .Select(c => new CategoryStat(c.Id, c.Name, c.VideoCount))
            .OrderByDescending(c => c.VideoCount)
            .ToList();

        return Ok(new DashboardOverview(
            Counts: new DashboardOverviewCounts(totalVideos, readyVideos, pendingVideos, transcodingVideos, failedVideos),
            Recent24Hours: recent,
            QualityStats: qualityStats,
            SourceHealth: sourceHealth,
            Storage: storage,
            RecentFailed: recentFailed,
            RecentUploads: recentUploads,
            RecentCompleted: recentCompleted,
            CategoryStats: categoryStats,
            SystemMetrics: _systemMonitor.GetLatestMetrics()
        ));
    }

    private static IQueryable<DashboardVideoSummary> BuildVideoSummaryQuery(IQueryable<Video> query)
    {
        return query
            .Select(v => new DashboardVideoSummary(
                v.Id,
                v.Title,
                v.Status.ToString(),
                v.User.Username,
                v.Category != null ? v.Category.Name : null,
                v.CreatedAt,
                v.UpdatedAt,
                v.FileSize,
                v.TranscodeTasks
                    .Where(t => t.Status == TranscodeTaskStatus.Failed && t.ErrorMessage != null)
                    .OrderByDescending(t => t.Id)
                    .Select(t => t.ErrorMessage)
                    .FirstOrDefault()
            ));
    }

    private static long GetDirectorySize(string path)
    {
        try
        {
            if (!Directory.Exists(path))
            {
                return 0;
            }

            return Directory
                .EnumerateFiles(path, "*", SearchOption.AllDirectories)
                .Sum(file =>
                {
                    try { return new FileInfo(file).Length; }
                    catch { return 0; }
                });
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Dashboard statistics overview
    /// </summary>
    [HttpGet("stats")]
    public async Task<ActionResult<DashboardStats>> GetStats()
    {
        var totalVideos = await _db.Videos.CountAsync();
        var readyVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Ready);
        var pendingVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Pending);
        var failedVideos = await _db.Videos.CountAsync(v => v.Status == VideoStatus.Failed);
        var totalCategories = await _db.Categories.CountAsync();
        var totalUsers = await _db.Users.CountAsync();
        var totalViewCount = await _db.Videos.SumAsync(v => v.ViewCount);

        // Category distribution
        var categoryStats = (await _db.Categories
            .Select(c => new { c.Id, c.Name, VideoCount = c.Videos.Count })
            .ToListAsync())
            .Select(c => new CategoryStat(c.Id, c.Name, c.VideoCount))
            .OrderByDescending(c => c.VideoCount)
            .ToList();

        // Storage usage
        var storagePath = _config["Storage:BasePath"] ?? "D:\\VideoStorage";
        long totalStorageBytes = 0;
        int videoFileCount = 0;
        int thumbnailFileCount = 0;

        try
        {
            var hlsDir = Path.Combine(storagePath, "hls");
            if (Directory.Exists(hlsDir))
            {
                var hlsFiles = Directory.GetFiles(hlsDir, "*", SearchOption.AllDirectories);
                videoFileCount = hlsFiles.Length;
                totalStorageBytes += hlsFiles.Sum(f => new FileInfo(f).Length);
            }

            var thumbDir = Path.Combine(storagePath, "thumbnails");
            if (Directory.Exists(thumbDir))
            {
                var thumbFiles = Directory.GetFiles(thumbDir);
                thumbnailFileCount = thumbFiles.Length;
                totalStorageBytes += thumbFiles.Sum(f => new FileInfo(f).Length);
            }
        }
        catch (Exception) { /* If storage dir doesn't exist yet */ }

        var stats = new DashboardStats(
            TotalVideos: totalVideos,
            ReadyVideos: readyVideos,
            PendingVideos: pendingVideos,
            FailedVideos: failedVideos,
            TotalCategories: totalCategories,
            TotalUsers: totalUsers,
            TotalStorageBytes: totalStorageBytes,
            TotalViewCount: totalViewCount,
            CategoryStats: categoryStats
        );

        return Ok(stats);
    }

    /// <summary>
    /// Get storage usage details
    /// </summary>
    [HttpGet("storage")]
    public Task<ActionResult<StorageUsage>> GetStorageUsage()
    {
        var storagePath = _config["Storage:BasePath"] ?? "D:\\VideoStorage";
        long usedBytes = 0;
        int videoFileCount = 0;
        int thumbnailFileCount = 0;

        try
        {
            var hlsDir = Path.Combine(storagePath, "hls");
            if (Directory.Exists(hlsDir))
            {
                var hlsFiles = Directory.GetFiles(hlsDir, "*", SearchOption.AllDirectories);
                videoFileCount = hlsFiles.Length;
                usedBytes += hlsFiles.Sum(f => new FileInfo(f).Length);
            }

            var thumbDir = Path.Combine(storagePath, "thumbnails");
            if (Directory.Exists(thumbDir))
            {
                var thumbFiles = Directory.GetFiles(thumbDir);
                thumbnailFileCount = thumbFiles.Length;
                usedBytes += thumbFiles.Sum(f => new FileInfo(f).Length);
            }
        }
        catch (Exception) { }

        return Task.FromResult<ActionResult<StorageUsage>>(Ok(new StorageUsage(usedBytes, videoFileCount, thumbnailFileCount)));
    }

    /// <summary>
    /// Get videos that need attention (pending + failed)
    /// </summary>
    [HttpGet("videos/pending")]
    public async Task<ActionResult<List<object>>> GetPendingVideos()
    {
        var videos = await _db.Videos
            .Include(v => v.User)
            .Include(v => v.Category)
            .Where(v => v.Status == VideoStatus.Pending || v.Status == VideoStatus.Failed)
            .OrderByDescending(v => v.CreatedAt)
            .Select(v => new
            {
                v.Id,
                v.Title,
                v.Status,
                Uploader = v.User.Username,
                Category = v.Category != null ? v.Category.Name : null,
                v.CreatedAt,
                ErrorMessages = v.TranscodeTasks
                    .Where(t => t.Status == TranscodeTaskStatus.Failed)
                    .Select(t => t.ErrorMessage)
                    .ToList()
            })
            .Take(50)
            .ToListAsync();

        return Ok(videos);
    }

    /// <summary>
    /// Get recent uploads (last 30 days, grouped by day)
    /// </summary>
    [HttpGet("upload-trend")]
    public async Task<ActionResult<List<object>>> GetUploadTrend([FromQuery] int days = 30)
    {
        var startDate = DateTime.UtcNow.AddDays(-days);
        var trend = await _db.Videos
            .Where(v => v.CreatedAt >= startDate)
            .GroupBy(v => v.CreatedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .OrderBy(g => g.Date)
            .ToListAsync();

        return Ok(trend);
    }

    /// <summary>
    /// Get top viewed videos
    /// </summary>
    [HttpGet("top-viewed")]
    public async Task<ActionResult<List<object>>> GetTopViewed([FromQuery] int count = 10)
    {
        var videos = await _db.Videos
            .Include(v => v.User)
            .Include(v => v.Category)
            .OrderByDescending(v => v.ViewCount)
            .Take(count)
            .Select(v => new
            {
                v.Id,
                v.Title,
                v.ViewCount,
                v.Status,
                Uploader = v.User.Username,
                Category = v.Category != null ? v.Category.Name : null,
                v.CreatedAt
            })
            .ToListAsync();

        return Ok(videos);
    }

    /// <summary>
    /// Get transcode queue status (active + queued videos with progress)
    /// </summary>
    [HttpGet("transcode-queue")]
    public async Task<ActionResult<object>> GetTranscodeQueue()
    {
        // Active transcoding videos
        var activeVideos = await _db.Videos
            .Include(v => v.User)
            .Include(v => v.TranscodeTasks)
            .Where(v => v.Status == VideoStatus.Transcoding)
            .OrderByDescending(v => v.UpdatedAt)
            .Select(v => new
            {
                v.Id,
                v.Title,
                v.Status,
                Uploader = v.User.Username,
                v.UpdatedAt,
                Tasks = v.TranscodeTasks.Select(t => new
                {
                    t.Quality,
                    t.Status,
                    t.Progress,
                    t.StartedAt,
                    t.ErrorMessage
                }).ToList()
            })
            .ToListAsync();

        // Pending videos (waiting in queue)
        var pendingVideos = await _db.Videos
            .Include(v => v.User)
            .Where(v => v.Status == VideoStatus.Pending)
            .OrderBy(v => v.CreatedAt)
            .Select(v => new
            {
                v.Id,
                v.Title,
                v.Status,
                Uploader = v.User.Username,
                v.CreatedAt,
                QueuePosition = 0 // Will be filled below
            })
            .ToListAsync();

        // Failed videos (recent, retryable)
        var failedVideos = await _db.Videos
            .Include(v => v.User)
            .Include(v => v.TranscodeTasks)
            .Where(v => v.Status == VideoStatus.Failed)
            .OrderByDescending(v => v.UpdatedAt)
            .Take(10)
            .Select(v => new
            {
                v.Id,
                v.Title,
                Uploader = v.User.Username,
                v.UpdatedAt,
                ErrorMessages = v.TranscodeTasks
                    .Where(t => t.Status == TranscodeTaskStatus.Failed)
                    .Select(t => t.ErrorMessage)
                    .ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            ActiveVideos = activeVideos,
            PendingVideos = pendingVideos.Select((v, i) => new { v.Id, v.Title, v.Status, v.Uploader, v.CreatedAt, QueuePosition = i + 1 }),
            FailedVideos = failedVideos,
            QueueLength = pendingVideos.Count,
            ActiveCount = activeVideos.Count
        });
    }

    /// <summary>
    /// Get system resource metrics (CPU, Memory, GPU, Disk)
    /// </summary>
    [HttpGet("system-metrics")]
    public ActionResult GetSystemMetrics()
    {
        var metrics = _systemMonitor.GetLatestMetrics();
        return Ok(metrics);
    }

    /// <summary>
    /// Get all system settings (transcode engine config etc.)
    /// </summary>
    [HttpGet("settings")]
    public async Task<ActionResult<SettingsResponse>> GetSettings()
    {
        var engine = await _settingsService.GetTranscodeSettingsAsync();
        return Ok(new SettingsResponse { TranscodeEngine = engine });
    }

    /// <summary>
    /// Update system settings
    /// </summary>
    [HttpPut("settings")]
    public async Task<ActionResult<SettingsResponse>> UpdateSettings([FromBody] UpdateSettingsRequest request)
    {
        if (request.TranscodeEngine != null)
        {
            await _settingsService.UpdateTranscodeSettingsAsync(request.TranscodeEngine);
        }

        var engine = await _settingsService.GetTranscodeSettingsAsync();
        return Ok(new SettingsResponse { TranscodeEngine = engine });
    }

    /// <summary>
    /// Reset transcode settings to factory defaults
    /// </summary>
    [HttpPost("settings/transcode/reset")]
    public async Task<ActionResult<SettingsResponse>> ResetTranscodeSettings()
    {
        var engine = await _settingsService.ResetTranscodeDefaultsAsync();
        return Ok(new SettingsResponse { TranscodeEngine = engine });
    }

    // ===== User Management =====

    /// <summary>
    /// Get all users list (admin only)
    /// </summary>
    [HttpGet("users")]
    public async Task<ActionResult<List<object>>> GetUsers([FromQuery] string? search)
    {
        var query = _db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(u => u.Username.Contains(search) || u.Email.Contains(search));
        }

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Email,
                u.Role,
                u.CreatedAt
            })
            .ToListAsync();

        return Ok(users);
    }

    /// <summary>
    /// Create a new user (admin only)
    /// </summary>
    [HttpPost("users")]
    public async Task<ActionResult> CreateUser([FromBody] AdminCreateUserRequest request)
    {
        if (await _db.Users.AnyAsync(u => u.Username == request.Username))
            return BadRequest(new { Message = "用户名已存在" });
        if (await _db.Users.AnyAsync(u => u.Email == request.Email))
            return BadRequest(new { Message = "邮箱已被使用" });

        var user = new User
        {
            Username = request.Username,
            Email = request.Email,
            PasswordHash = await _authService.HashPasswordAsync(request.Password),
            Role = request.Role ?? "User",
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new { user.Id, user.Username, user.Email, user.Role, user.CreatedAt });
    }

    /// <summary>
    /// Update user role (admin only, cannot demote self)
    /// </summary>
    [HttpPut("users/{id:int}")]
    public async Task<ActionResult> UpdateUser(int id, [FromBody] AdminUpdateUserRequest request)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { Message = "用户不存在" });

        var currentUserId = GetCurrentUserId();
        if (user.Id == currentUserId && request.Role != null && request.Role != "Admin")
            return BadRequest(new { Message = "不能降级自己的管理员角色" });

        if (request.Role != null)
        {
            if (request.Role != "Admin" && request.Role != "User")
                return BadRequest(new { Message = "角色只能是 Admin 或 User" });

            // Don't allow demoting the last admin
            if (user.Role == "Admin" && request.Role != "Admin")
            {
                var adminCount = await _db.Users.CountAsync(u => u.Role == "Admin");
                if (adminCount <= 1)
                    return BadRequest(new { Message = "不能移除最后一个管理员" });
            }

            user.Role = request.Role;
        }

        if (!string.IsNullOrWhiteSpace(request.NewPassword))
            user.PasswordHash = await _authService.HashPasswordAsync(request.NewPassword);

        await _db.SaveChangesAsync();
        return Ok(new { user.Id, user.Username, user.Email, user.Role });
    }

    /// <summary>
    /// Delete user (admin only, cannot delete self)
    /// </summary>
    [HttpDelete("users/{id:int}")]
    public async Task<ActionResult> DeleteUser(int id)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null) return NotFound(new { Message = "用户不存在" });

        var currentUserId = GetCurrentUserId();
        if (user.Id == currentUserId)
            return BadRequest(new { Message = "不能删除自己的账号" });

        if (user.Role == "Admin")
        {
            var adminCount = await _db.Users.CountAsync(u => u.Role == "Admin");
            if (adminCount <= 1)
                return BadRequest(new { Message = "不能删除最后一个管理员" });
        }

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return Ok();
    }

    private int GetCurrentUserId()
    {
        var claim = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
    }

    // ===== API Key Management =====

    [HttpGet("apikeys")]
    public async Task<ActionResult<List<object>>> GetApiKeys()
    {
        var keys = await _db.ApiKeys
            .OrderByDescending(k => k.CreatedAt)
            .Select(k => new
            {
                k.Id,
                k.Key,
                k.Name,
                k.VideoId,
                k.IsActive,
                k.CreatedAt
            })
            .ToListAsync();

        return Ok(keys);
    }

    [HttpPost("apikeys")]
    public async Task<ActionResult<object>> CreateApiKey([FromBody] CreateApiKeyRequest request)
    {
        var key = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N").Substring(0, 16);
        var apiKey = new ApiKey
        {
            Key = key,
            Name = request.Name,
            VideoId = request.VideoId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.ApiKeys.Add(apiKey);
        await _db.SaveChangesAsync();

        return Ok(new { apiKey.Id, apiKey.Key, apiKey.Name, apiKey.VideoId, apiKey.IsActive, apiKey.CreatedAt });
    }

    [HttpDelete("apikeys/{id:int}")]
    public async Task<ActionResult> DeleteApiKey(int id)
    {
        var key = await _db.ApiKeys.FindAsync(id);
        if (key == null) return NotFound();
        _db.ApiKeys.Remove(key);
        await _db.SaveChangesAsync();
        return Ok();
    }
}
