using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoHub.Core.DTOs;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Api.Controllers;

[ApiController]
[Route("api/transcode")]
[Authorize]
public class TranscodeController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ITranscodeService _transcodeService;

    public TranscodeController(AppDbContext db, ITranscodeService transcodeService)
    {
        _db = db;
        _transcodeService = transcodeService;
    }

    [HttpGet("{videoId:guid}")]
    public async Task<ActionResult<List<TranscodeTaskDto>>> GetTranscodeStatus(Guid videoId)
    {
        var tasks = await _db.TranscodeTasks
            .Where(t => t.VideoId == videoId)
            .Select(t => new TranscodeTaskDto(t.Quality, t.Status.ToString(), t.Progress, t.ErrorMessage))
            .ToListAsync();

        return Ok(tasks);
    }

    [HttpPost("{videoId:guid}/retry")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RetryTranscode(Guid videoId)
    {
        var video = await _db.Videos.FindAsync(videoId);
        if (video == null) return NotFound();

        await _transcodeService.RetryAsync(videoId);
        return Ok(new { message = "已重新加入转码队列" });
    }
}
