using VideoHub.Core.Enums;

namespace VideoHub.Core.Entities;

public class TranscodeTask
{
    public int Id { get; set; }
    public Guid VideoId { get; set; }
    public Video Video { get; set; } = null!;
    public string Quality { get; set; } = string.Empty; // "360p", "720p", "1080p"
    public TranscodeTaskStatus Status { get; set; } = TranscodeTaskStatus.Pending;
    public int Progress { get; set; } = 0;
    public string? ErrorMessage { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
