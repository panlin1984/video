using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using VideoHub.Core.DTOs;
using VideoHub.Core.Entities;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Infrastructure.Services;

/// <summary>
/// 系统设置管理服务。
/// 使用内存缓存减少数据库查询，每次写入时刷新缓存。
/// </summary>
public class SettingsService : ISettingsService
{
    private const string TranscodeKey = "transcode:engine";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SettingsService> _logger;
    private TranscodeEngineSettings? _cachedSettings;
    private readonly SemaphoreSlim _cacheLock = new(1, 1);

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = null,
        WriteIndented = false
    };

    public SettingsService(IServiceScopeFactory scopeFactory, ILogger<SettingsService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<TranscodeEngineSettings> GetTranscodeSettingsAsync()
    {
        if (_cachedSettings != null) return _cachedSettings;

        await _cacheLock.WaitAsync();
        try
        {
            if (_cachedSettings != null) return _cachedSettings;

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var record = await db.SystemSettings
                .AsNoTrackingWithIdentityResolution()
                .FirstOrDefaultAsync(s => s.Key == TranscodeKey);

            if (record != null)
            {
                try
                {
                    _cachedSettings = JsonSerializer.Deserialize<TranscodeEngineSettings>(record.Value, JsonOpts)
                        ?? new TranscodeEngineSettings();
                }
                catch
                {
                    _logger.LogWarning("Failed to deserialize transcode settings, using defaults");
                    _cachedSettings = new TranscodeEngineSettings();
                }
            }
            else
            {
                _logger.LogInformation("No transcode settings found, using defaults and saving to DB");
                _cachedSettings = new TranscodeEngineSettings();
                await SaveSettingsInternalAsync(db, _cachedSettings);
            }

            return _cachedSettings;
        }
        finally
        {
            _cacheLock.Release();
        }
    }

    public async Task UpdateTranscodeSettingsAsync(TranscodeEngineSettings settings)
    {
        await _cacheLock.WaitAsync();
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await SaveSettingsInternalAsync(db, settings);
            _cachedSettings = settings;
        }
        finally
        {
            _cacheLock.Release();
        }
    }

    public async Task<TranscodeEngineSettings> ResetTranscodeDefaultsAsync()
    {
        var defaults = new TranscodeEngineSettings();
        await UpdateTranscodeSettingsAsync(defaults);
        return defaults;
    }

    private async Task SaveSettingsInternalAsync(AppDbContext db, TranscodeEngineSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOpts);
        var record = await db.SystemSettings.FirstOrDefaultAsync(s => s.Key == TranscodeKey);

        if (record != null)
        {
            record.Value = json;
            record.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            db.SystemSettings.Add(new SystemSetting
            {
                Key = TranscodeKey,
                Value = json,
                UpdatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
        _logger.LogInformation("Transcode settings updated");
    }
}
