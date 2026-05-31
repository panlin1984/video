using VideoHub.Core.Enums;

namespace VideoHub.Core.Entities;

public class Video
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int? CategoryId { get; set; }
    public Category? Category { get; set; }

    public VideoStatus Status { get; set; } = VideoStatus.Pending;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string HlsBasePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public int? Duration { get; set; }
    public long FileSize { get; set; } = 0; // 原文件大小（字节）
    public int ViewCount { get; set; } = 0;
    public VideoVisibility Visibility { get; set; } = VideoVisibility.Public;
    public string? EncryptionKey { get; set; } // AES-128 key (base64)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<TranscodeTask> TranscodeTasks { get; set; } = new List<TranscodeTask>();
}
