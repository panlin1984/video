using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VideoHub.Core.DTOs;
using VideoHub.Core.Enums;
using VideoHub.Core.Entities;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Api.Controllers;

[ApiController]
[Route("api/upload")]
[Authorize]
public class UploadController : ControllerBase
{
    private static readonly string[] AllowedVideoExtensions =
        { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm", ".m4v", ".mpg", ".mpeg" };

    private const long MaxChunkSizeBytes = 10 * 1024 * 1024; // 10MB
    private const long MaxTotalSizeBytes = 5L * 1024 * 1024 * 1024; // 5GB
    private const long MaxTotalChunks = MaxTotalSizeBytes / MaxChunkSizeBytes;

    private readonly AppDbContext _db;
    private readonly IStorageService _storage;
    private readonly IChunkUploadRepository _chunkRepo;
    private readonly ITranscodeService _transcodeService;
    private readonly ILogger<UploadController> _logger;

    public UploadController(
        AppDbContext db,
        IStorageService storage,
        IChunkUploadRepository chunkRepo,
        ITranscodeService transcodeService,
        ILogger<UploadController> logger)
    {
        _db = db;
        _storage = storage;
        _chunkRepo = chunkRepo;
        _transcodeService = transcodeService;
        _logger = logger;
    }

    [HttpPost("init")]
    public async Task<ActionResult<InitUploadResponse>> InitUpload([FromBody] InitUploadRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Validate file extension
        var ext = Path.GetExtension(request.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedVideoExtensions.Contains(ext))
            return BadRequest(new { message = $"不支持的文件格式，允许的格式：{string.Join(", ", AllowedVideoExtensions)}" });

        // Validate total size
        if (request.TotalChunks <= 0)
            return BadRequest(new { message = "分块数量必须大于 0" });

        if (request.TotalChunks > MaxTotalChunks)
            return BadRequest(new { message = $"文件过大，最大支持 {MaxTotalSizeBytes / (1024 * 1024 * 1024)}GB" });

        var uploadId = Guid.NewGuid();
        var tempDir = _storage.GetTempUploadDir(uploadId);
        Directory.CreateDirectory(tempDir);

        var chunkUpload = new ChunkUpload
        {
            Id = uploadId,
            UserId = userId,
            FileName = request.FileName,
            TotalChunks = request.TotalChunks,
            UploadedChunks = "[]",
            TempPath = tempDir
        };

        await _chunkRepo.CreateAsync(chunkUpload);

        return Ok(new InitUploadResponse(uploadId));
    }

    [HttpGet("{uploadId:guid}/status")]
    public async Task<ActionResult<UploadStatusResponse>> GetUploadStatus(Guid uploadId)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var upload = await _chunkRepo.GetByIdAsync(uploadId);

        if (upload == null || upload.UserId != userId)
            return NotFound();

        var uploadedChunks = JsonSerializer.Deserialize<List<int>>(upload.UploadedChunks) ?? new List<int>();
        return Ok(new UploadStatusResponse(uploadId, uploadedChunks, upload.TotalChunks));
    }

    [HttpPost("chunk")]
    [RequestSizeLimit(10 * 1024 * 1024)] // 10MB max chunk size
    public async Task<IActionResult> UploadChunk(
        [FromForm] Guid uploadId,
        [FromForm] int chunkIndex,
        IFormFile file)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var upload = await _chunkRepo.GetByIdAsync(uploadId);

        if (upload == null || upload.UserId != userId)
            return NotFound();

        if (chunkIndex < 0 || chunkIndex >= upload.TotalChunks)
            return BadRequest(new { message = "无效的分块索引" });

        var chunkPath = _storage.GetTempChunkPath(uploadId, chunkIndex);
        using (var stream = new FileStream(chunkPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        await _chunkRepo.AddChunkIndexAsync(uploadId, chunkIndex);

        // Re-read from DB after update for accurate count
        var updated = await _chunkRepo.GetByIdAsync(uploadId);
        var uploadedCount = 0;
        if (updated != null)
        {
            var list = JsonSerializer.Deserialize<List<int>>(updated.UploadedChunks) ?? new List<int>();
            uploadedCount = list.Count;
        }
        return Ok(new { chunkIndex, uploaded = uploadedCount, total = upload.TotalChunks });
    }

    [HttpPost("complete")]
    public async Task<ActionResult<object>> CompleteUpload([FromBody] CompleteUploadRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var upload = await _chunkRepo.GetByIdAsync(request.UploadId);

        if (upload == null || upload.UserId != userId)
            return NotFound();

        // Verify chunks by checking actual files on disk (not DB record, which may be inaccurate)
        var tempDir = upload.TempPath;
        var missingChunks = new List<int>();
        for (int i = 0; i < upload.TotalChunks; i++)
        {
            var chunkPath = _storage.GetTempChunkPath(request.UploadId, i);
            if (!System.IO.File.Exists(chunkPath))
                missingChunks.Add(i);
        }

        if (missingChunks.Count > 0)
        {
            return BadRequest(new { message = $"缺少分块，已有 {upload.TotalChunks - missingChunks.Count}/{upload.TotalChunks}。缺少的分块：[{string.Join(", ", missingChunks)}]" });
        }

        // Create video record
        var videoId = Guid.NewGuid();
        var originalDir = Path.GetDirectoryName(_storage.GetOriginalFilePath(videoId, upload.FileName))!;
        Directory.CreateDirectory(originalDir);

        var finalPath = _storage.GetOriginalFilePath(videoId, upload.FileName);

        // Merge chunks
        try
        {
            await MergeChunksAsync(upload, finalPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to merge chunks for upload {UploadId}", request.UploadId);
            return StatusCode(500, new { message = "文件合并失败" });
        }

        var video = new Video
        {
            Id = videoId,
            Title = request.Title,
            Description = request.Description ?? string.Empty,
            UserId = userId,
            CategoryId = request.CategoryId,
            OriginalFileName = upload.FileName,
            StoragePath = finalPath,
            FileSize = new System.IO.FileInfo(finalPath).Length,
            Visibility = request.Visibility != null && Enum.TryParse<VideoVisibility>(request.Visibility, out var vv) ? vv : VideoVisibility.Public
        };

        _db.Videos.Add(video);
        await _db.SaveChangesAsync();

        // Cleanup temp upload (DB record)
        await _chunkRepo.DeleteAsync(request.UploadId);

        // Cleanup temp dir
        try
        {
            Directory.Delete(upload.TempPath, true);
        }
        catch { }

        // Enqueue transcoding
        await _transcodeService.EnqueueAsync(videoId);

        return Ok(new { videoId, message = "上传成功，正在转码..." });
    }

    [HttpDelete("{uploadId:guid}/cancel")]
    public async Task<IActionResult> CancelUpload(Guid uploadId)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var upload = await _chunkRepo.GetByIdAsync(uploadId);

        if (upload == null || upload.UserId != userId)
            return NotFound();

        // Cleanup temp dir
        try
        {
            if (Directory.Exists(upload.TempPath))
                Directory.Delete(upload.TempPath, true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete temp dir for upload {UploadId}", uploadId);
        }

        // Remove DB record
        await _chunkRepo.DeleteAsync(uploadId);

        return Ok(new { message = "上传已取消" });
    }

    private async Task MergeChunksAsync(ChunkUpload upload, string outputPath)
    {
        using var outputStream = new FileStream(outputPath, FileMode.Create, FileAccess.Write);

        for (int i = 0; i < upload.TotalChunks; i++)
        {
            var chunkPath = _storage.GetTempChunkPath(upload.Id, i);
            using var chunkStream = new FileStream(chunkPath, FileMode.Open, FileAccess.Read);
            await chunkStream.CopyToAsync(outputStream);
        }
    }
}
