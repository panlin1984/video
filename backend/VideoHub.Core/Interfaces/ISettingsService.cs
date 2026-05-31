using VideoHub.Core.DTOs;

namespace VideoHub.Core.Interfaces;

public interface ISettingsService
{
    Task<TranscodeEngineSettings> GetTranscodeSettingsAsync();
    Task UpdateTranscodeSettingsAsync(TranscodeEngineSettings settings);
    Task<TranscodeEngineSettings> ResetTranscodeDefaultsAsync();
}
