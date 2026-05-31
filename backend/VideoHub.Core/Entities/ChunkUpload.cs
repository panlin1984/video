namespace VideoHub.Core.Entities;

public class ChunkUpload
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string FileName { get; set; } = string.Empty;
    public int TotalChunks { get; set; }
    public string UploadedChunks { get; set; } = "[]"; // JSON array of uploaded chunk indices
    public string TempPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public byte[]? RowVersion { get; set; } // Optimistic concurrency token
}
