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

/// <summary>
/// Public player API — accessible via API key (no JWT required).
/// Used by embedded player pages on external learning platforms.
/// </summary>
[ApiController]
[Route("api/player")]
[AllowAnonymous]
public class PlayerController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IStorageService _storage;
    private readonly PlayTokenStore _tokenStore;

    public PlayerController(AppDbContext db, IStorageService storage, PlayTokenStore tokenStore)
    {
        _db = db;
        _storage = storage;
        _tokenStore = tokenStore;
    }

    /// <summary>
    /// Get video info for player. Requires valid API key in query param.
    /// </summary>
    [HttpGet("video/{videoId:guid}")]
    public async Task<IActionResult> GetVideoForPlayer(Guid videoId, [FromQuery] string apikey)
    {
        if (string.IsNullOrWhiteSpace(apikey))
            return Unauthorized(new { message = "Missing API key" });

        // Validate API key
        var key = await _db.ApiKeys
            .FirstOrDefaultAsync(k => k.Key == apikey && k.IsActive);

        if (key == null)
            return Unauthorized(new { message = "Invalid API key" });

        // Check video restriction
        if (key.VideoId.HasValue && key.VideoId.Value != videoId)
            return Unauthorized(new { message = "API key not authorized for this video" });

        // Load video
        var video = await _db.Videos
            .Include(v => v.User)
            .Include(v => v.Category)
            .FirstOrDefaultAsync(v => v.Id == videoId);

        if (video == null)
            return NotFound(new { message = "Video not found" });

        if (video.Status != VideoStatus.Ready)
            return Ok(new
            {
                video.Id,
                video.Title,
                video.Description,
                Status = video.Status.ToString(),
                video.Duration,
                video.ViewCount,
                Uploader = video.User.Username,
                CategoryName = video.Category?.Name,
                video.CreatedAt,
                PlayUrl = (string?)null,
                Message = StatusText(video.Status)
            });

        // Build absolute HLS URL so external platforms can load it directly
        var hlsRelative = _storage.GetHlsUrl(videoId);
        var sep = hlsRelative.Contains('?') ? '&' : '?';
        var baseScheme = Request.Scheme;
        var baseHost = Request.Host.Value;
        var apikeyEncoded = Uri.EscapeDataString(apikey);

        return Ok(new
        {
            video.Id,
            video.Title,
            video.Description,
            Status = video.Status.ToString(),
            video.Duration,
            video.ViewCount,
            Uploader = video.User.Username,
            CategoryName = video.Category?.Name,
            video.CreatedAt,
            PlayUrl = $"{baseScheme}://{baseHost}{hlsRelative}{sep}apikey={apikeyEncoded}",
            Qualities = new[] { "360p", "720p", "1080p" }
                .Where(q => System.IO.Directory.Exists(Path.Combine(video.HlsBasePath, q)))
                .ToArray()
        });
    }

    /// <summary>
    /// Register a short-lived play token.
    /// Called by IMS server-side with the API key.
    /// Returns a temporary token that expires in 30 minutes.
    /// </summary>
    [HttpPost("register-token")]
    public IActionResult RegisterToken([FromBody] RegisterTokenRequest request)
    {
        // Validate the API key
        var key = _db.ApiKeys.FirstOrDefault(k => k.Key == request.ApiKey && k.IsActive);
        if (key == null)
            return Unauthorized(new { error = "Invalid API key" });

        if (key.VideoId.HasValue && key.VideoId.Value != request.VideoId)
            return Unauthorized(new { error = "API key not authorized for this video" });

        var token = _tokenStore.Register(request.ApiKey, request.VideoId, request.ExpiryMinutes > 0 ? request.ExpiryMinutes : 30);

        return Ok(new { token, expiresInMinutes = request.ExpiryMinutes > 0 ? request.ExpiryMinutes : 30 });
    }

    private static string StatusText(VideoStatus status) => status switch
    {
        VideoStatus.Pending => "视频等待转码中",
        VideoStatus.Transcoding => "视频正在转码中",
        VideoStatus.Failed => "视频转码失败",
        _ => "视频就绪"
    };
}
