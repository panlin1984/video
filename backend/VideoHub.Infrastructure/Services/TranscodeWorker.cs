using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VideoHub.Core.Enums;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Infrastructure.Services;

public class TranscodeWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TranscodeQueue _queue;
    private readonly SemaphoreSlim _semaphore;
    private readonly ILogger<TranscodeWorker> _logger;
    private readonly int _maxConcurrentJobs;

    public TranscodeWorker(
        IServiceScopeFactory scopeFactory,
        TranscodeQueue queue,
        ILogger<TranscodeWorker> logger,
        int maxConcurrentJobs = 2)
    {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _logger = logger;
        _maxConcurrentJobs = maxConcurrentJobs;
        _semaphore = new SemaphoreSlim(maxConcurrentJobs, maxConcurrentJobs);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TranscodeWorker started with max {Max} concurrent jobs", _maxConcurrentJobs);

        // Restore pending/stuck transcoding videos on startup
        await RestorePendingJobsAsync(stoppingToken);

        await foreach (var videoId in _queue.ReadAllAsync(stoppingToken))
        {
            await _semaphore.WaitAsync(stoppingToken);

            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var transcodeService = scope.ServiceProvider.GetRequiredService<ITranscodeService>();
                    _logger.LogInformation("Processing transcode for video {VideoId}", videoId);
                    await transcodeService.TranscodeVideoAsync(videoId, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error transcoding video {VideoId}", videoId);
                }
                finally
                {
                    _semaphore.Release();
                }
            }, stoppingToken);
        }
    }

    private async Task RestorePendingJobsAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var pendingIds = await db.Videos
                .Where(v => v.Status == VideoStatus.Pending || v.Status == VideoStatus.Transcoding)
                .Select(v => v.Id)
                .ToListAsync(stoppingToken);

            foreach (var id in pendingIds)
            {
                _logger.LogInformation("Restoring transcode job for video {VideoId}", id);
                await _queue.EnqueueAsync(id, stoppingToken);
            }

            _logger.LogInformation("Restored {Count} pending transcode jobs", pendingIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to restore pending transcode jobs");
        }
    }
}
