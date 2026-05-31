using Microsoft.AspNetCore.SignalR;
using VideoHub.Api.Hubs;
using VideoHub.Core.Interfaces;

namespace VideoHub.Api;

public class SignalRProgressNotifier : ITranscodeProgressNotifier
{
    private readonly IHubContext<TranscodeHub> _hubContext;

    public SignalRProgressNotifier(IHubContext<TranscodeHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task NotifyProgressAsync(Guid videoId, string quality, int percent)
    {
        await _hubContext.Clients.Group($"video_{videoId}")
            .SendAsync("ReceiveProgress", new
            {
                videoId = videoId.ToString(),
                quality,
                percent
            });
    }

    public async Task NotifyCompletedAsync(Guid videoId, string status)
    {
        await _hubContext.Clients.Group($"video_{videoId}")
            .SendAsync("TranscodeCompleted", new
            {
                videoId = videoId.ToString(),
                status  // "Ready" or "Failed"
            });
    }
}
