namespace VideoHub.Core.Interfaces;

public interface ITranscodeProgressNotifier
{
    Task NotifyProgressAsync(Guid videoId, string quality, int percent);
    Task NotifyCompletedAsync(Guid videoId, string status);  // "Ready" or "Failed"
}
