using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;
using VideoHub.Infrastructure.Repositories;

namespace VideoHub.Infrastructure.Services;

public class ExpiredUploadCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredUploadCleanupService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(1);
    private readonly TimeSpan _expiryThreshold = TimeSpan.FromHours(24);

    public ExpiredUploadCleanupService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpiredUploadCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait a bit on startup before first check
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredUploadsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during expired upload cleanup");
            }

            try
            {
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CleanupExpiredUploadsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var chunkRepo = scope.ServiceProvider.GetRequiredService<IChunkUploadRepository>();
        var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();

        var expired = await chunkRepo.GetExpiredAsync(_expiryThreshold);

        if (expired.Count == 0)
            return;

        _logger.LogInformation("Cleaning up {Count} expired chunk uploads", expired.Count);

        foreach (var upload in expired)
        {
            try
            {
                // Delete temp directory
                var tempDir = storage.GetTempUploadDir(upload.Id);
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, true);

                // Delete DB record
                await chunkRepo.DeleteAsync(upload.Id);

                _logger.LogDebug("Cleaned up expired upload {UploadId} ({FileName})", upload.Id, upload.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to cleanup expired upload {UploadId}", upload.Id);
            }
        }
    }
}
