using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoHub.Core.DTOs;
using VideoHub.Core.Enums;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Api.Controllers;

[ApiController]
[Route("api/videos")]
[Authorize]
public class VideosController : ControllerBase
{
    private readonly IVideoRepository _videoRepo;
    private readonly AppDbContext _db;
    private readonly IStorageService _storage;
    private readonly ITranscodeService _transcodeService;

    public VideosController(IVideoRepository videoRepo, AppDbContext db, IStorageService storage, ITranscodeService transcodeService)
    {
        _videoRepo = videoRepo;
        _db = db;
        _storage = storage;
        _transcodeService = transcodeService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<VideoListItem>>> GetVideos([FromQuery] VideoQueryParams query)
    {
        var result = await _videoRepo.GetPagedAsync(query);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<VideoDetail>> GetVideo(Guid id)
    {
        var video = await _videoRepo.GetByIdAsync(id);
        if (video == null) return NotFound();

        HlsPlayUrls? playUrls = null;
        if (video.Status == VideoStatus.Ready)
        {
            var hlsBase = $"/hls/{video.Id}";
            playUrls = new HlsPlayUrls(
                $"{hlsBase}/master.m3u8",
                System.IO.File.Exists(Path.Combine(video.HlsBasePath, "360p", "playlist.m3u8")) ? $"{hlsBase}/360p/playlist.m3u8" : null,
                System.IO.File.Exists(Path.Combine(video.HlsBasePath, "720p", "playlist.m3u8")) ? $"{hlsBase}/720p/playlist.m3u8" : null,
                System.IO.File.Exists(Path.Combine(video.HlsBasePath, "1080p", "playlist.m3u8")) ? $"{hlsBase}/1080p/playlist.m3u8" : null
            );
        }

        var detail = new VideoDetail(
            video.Id,
            video.Title,
            video.Description,
            video.ThumbnailPath != null ? _storage.GetThumbnailUrl(video.Id) : null,
            video.Duration,
            video.ViewCount,
            video.Status.ToString(),
            new UserDto(video.User.Id, video.User.Username, video.User.Email, video.User.Role),
            video.Category?.Name,
            video.CategoryId,
            playUrls,
            video.TranscodeTasks.Select(t => new TranscodeTaskDto(
                t.Quality, t.Status.ToString(), t.Progress, t.ErrorMessage
            )).ToList(),
            video.CreatedAt,
            video.FileSize,
            video.StoragePath,
            video.HlsBasePath,
            video.OriginalFileName,
            video.Visibility.ToString()
        );

        return Ok(detail);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateVideo(Guid id, [FromBody] UpdateVideoRequest request)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video == null) return NotFound();

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");

        if (video.UserId != userId && !isAdmin)
            return Forbid();

        if (request.Title != null) video.Title = request.Title;
        if (request.Description != null) video.Description = request.Description;
        if (request.CategoryId.HasValue) video.CategoryId = request.CategoryId;
        if (request.Visibility != null && Enum.TryParse<VideoVisibility>(request.Visibility, out var vis))
            video.Visibility = vis;
        video.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(new { message = "更新成功" });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteVideo(Guid id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video == null) return NotFound();

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");

        if (video.UserId != userId && !isAdmin)
            return Forbid();

        // Delete files
        try
        {
            var hlsDir = _storage.GetHlsBasePath(id);
            if (Directory.Exists(hlsDir)) Directory.Delete(hlsDir, true);

            var originalDir = Path.GetDirectoryName(video.StoragePath);
            if (originalDir != null && Directory.Exists(originalDir)) Directory.Delete(originalDir, true);

            var thumbnailPath = _storage.GetThumbnailPath(id);
            if (System.IO.File.Exists(thumbnailPath)) System.IO.File.Delete(thumbnailPath);
        }
        catch (Exception)
        {
            // Log but don't fail the deletion
        }

        await _videoRepo.DeleteAsync(id);
        return Ok(new { message = "删除成功" });
    }

    [HttpPost("{id:guid}/view")]
    public async Task<IActionResult> RecordView(Guid id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video == null) return NotFound();

        video.ViewCount++;
        await _db.SaveChangesAsync();
        return Ok();
    }

    /// <summary>
    /// Admin: change video status (e.g. Failed → Pending to re-queue)
    /// </summary>
    [HttpPost("{id:guid}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] UpdateVideoStatusRequest request)
    {
        if (!Enum.TryParse<VideoStatus>(request.Status, true, out var targetStatus))
            return BadRequest(new { message = $"无效的状态值: {request.Status}" });

        var video = await _db.Videos
            .Include(v => v.TranscodeTasks)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (video == null) return NotFound();

        var oldStatus = video.Status;
        video.Status = targetStatus;
        video.UpdatedAt = DateTime.UtcNow;

        // Failed → Pending: reset all transcode tasks and re-enqueue
        if (targetStatus == VideoStatus.Pending && oldStatus == VideoStatus.Failed)
        {
            foreach (var task in video.TranscodeTasks)
            {
                task.Status = TranscodeTaskStatus.Pending;
                task.Progress = 0;
                task.ErrorMessage = null;
                task.StartedAt = null;
                task.CompletedAt = null;
            }
            await _db.SaveChangesAsync();
            await _transcodeService.EnqueueAsync(id);
        }
        else
        {
            await _db.SaveChangesAsync();
        }

        return Ok(new { message = $"状态已从 {oldStatus} 变更为 {targetStatus}", oldStatus = oldStatus.ToString(), newStatus = targetStatus.ToString() });
    }

    /// <summary>
    /// Admin: download original video file
    /// </summary>
    [HttpGet("{id:guid}/download")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadOriginal(Guid id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video == null) return NotFound();

        if (!System.IO.File.Exists(video.StoragePath))
            return NotFound(new { message = "原始文件不存在" });

        var ext = Path.GetExtension(video.OriginalFileName).ToLowerInvariant();
        var contentType = ext switch
        {
            ".mp4" => "video/mp4",
            ".mkv" => "video/x-matroska",
            ".avi" => "video/x-msvideo",
            ".mov" => "video/quicktime",
            ".webm" => "video/webm",
            _ => "application/octet-stream"
        };

        return PhysicalFile(video.StoragePath, contentType, video.OriginalFileName);
    }

    /// <summary>
    /// Batch delete videos (Admin or owner of all videos)
    /// </summary>
    [HttpPost("batch-delete")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BatchDelete([FromBody] BatchDeleteRequest request)
    {
        if (request.VideoIds.Count == 0)
            return BadRequest(new { message = "视频 ID 列表不能为空" });
        if (request.VideoIds.Count > 100)
            return BadRequest(new { message = "单次最多删除 100 个视频" });

        var videos = await _db.Videos
            .Where(v => request.VideoIds.Contains(v.Id))
            .ToListAsync();

        var deletedCount = 0;
        foreach (var video in videos)
        {
            // Delete files
            try
            {
                var hlsDir = _storage.GetHlsBasePath(video.Id);
                if (Directory.Exists(hlsDir)) Directory.Delete(hlsDir, true);

                var originalDir = Path.GetDirectoryName(video.StoragePath);
                if (originalDir != null && Directory.Exists(originalDir)) Directory.Delete(originalDir, true);

                var thumbnailPath = _storage.GetThumbnailPath(video.Id);
                if (System.IO.File.Exists(thumbnailPath)) System.IO.File.Delete(thumbnailPath);
            }
            catch (Exception) { /* Log but don't fail */ }

            _db.Videos.Remove(video);
            deletedCount++;
        }

        await _db.SaveChangesAsync();
        return Ok(new { deleted = deletedCount, message = $"成功删除 {deletedCount} 个视频" });
    }

    /// <summary>
    /// Batch update category for videos (Admin only)
    /// </summary>
    [HttpPost("batch-update-category")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BatchUpdateCategory([FromBody] BatchUpdateCategoryRequest request)
    {
        if (request.VideoIds.Count == 0)
            return BadRequest(new { message = "视频 ID 列表不能为空" });
        if (request.VideoIds.Count > 100)
            return BadRequest(new { message = "单次最多更新 100 个视频" });

        var categoryExists = await _db.Categories.AnyAsync(c => c.Id == request.CategoryId);
        if (!categoryExists)
            return NotFound(new { message = "分类不存在" });

        var updatedCount = await _db.Videos
            .Where(v => request.VideoIds.Contains(v.Id))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(v => v.CategoryId, request.CategoryId)
                .SetProperty(v => v.UpdatedAt, DateTime.UtcNow));

        return Ok(new { updated = updatedCount, message = $"成功更新 {updatedCount} 个视频的分类" });
    }

    /// <summary>
    /// Serve HLS AES-128 decryption key (authenticated).
    /// Called by hls.js player when playing encrypted content.
    /// </summary>
    [HttpGet("/api/hls/key/{videoId:guid}")]
    public async Task<IActionResult> GetHlsKey(Guid videoId)
    {
        var video = await _db.Videos.FindAsync(videoId);
        if (video == null || string.IsNullOrEmpty(video.EncryptionKey))
            return NotFound();

        // Only serve key to authenticated users who own the video or are admin
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isAdmin = User.IsInRole("Admin");
        if (video.UserId != userId && !isAdmin)
            return Forbid();

        var keyBytes = Convert.FromBase64String(video.EncryptionKey);
        return File(keyBytes, "application/octet-stream");
    }
}
