using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace VideoHub.Api.Hubs;

[Authorize]
public class TranscodeHub : Hub
{
    public async Task JoinVideoGroup(string videoId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"video_{videoId}");
    }

    public async Task LeaveVideoGroup(string videoId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"video_{videoId}");
    }
}
