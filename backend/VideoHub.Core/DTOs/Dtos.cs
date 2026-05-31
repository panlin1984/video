using System.ComponentModel.DataAnnotations;
using VideoHub.Core.Interfaces;

namespace VideoHub.Core.DTOs;

// Auth DTOs
public record RegisterRequest(
    [Required, MinLength(3), MaxLength(50)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);

public record LoginRequest(
    [Required] string UsernameOrEmail,
    [Required] string Password
);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    UserDto User
);

public record RefreshTokenRequest([Required] string Token);

// User DTO
public record UserDto(int Id, string Username, string Email, string Role);

// Video DTOs
public record VideoListItem(
    Guid Id,
    string Title,
    string? ThumbnailUrl,
    int? Duration,
    int ViewCount,
    string Status,
    string UploaderName,
    string? CategoryName,
    DateTime CreatedAt,
    long FileSize,
    string StoragePath,
    string? HlsBasePath,
    int UploaderId,
    string OriginalFileName,
    DateTime UpdatedAt,
    string Visibility
);

public record VideoDetail(
    Guid Id,
    string Title,
    string Description,
    string? ThumbnailUrl,
    int? Duration,
    int ViewCount,
    string Status,
    UserDto Uploader,
    string? CategoryName,
    int? CategoryId,
    HlsPlayUrls? PlayUrls,
    List<TranscodeTaskDto> TranscodeTasks,
    DateTime CreatedAt,
    long FileSize,
    string StoragePath,
    string? HlsBasePath,
    string OriginalFileName,
    string Visibility
);

public record HlsPlayUrls(string Master, string? Q360p, string? Q720p, string? Q1080p);

public record TranscodeTaskDto(
    string Quality,
    string Status,
    int Progress,
    string? ErrorMessage
);

public record UpdateVideoRequest(
    string? Title,
    string? Description,
    int? CategoryId,
    string? Visibility
);

public record VideoQueryParams
{
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public string? Status { get; init; }
    public int? UserId { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public int? DurationMin { get; init; }
    public int? DurationMax { get; init; }
    public int? ViewCountMin { get; init; }
    public int? ViewCountMax { get; init; }
    public string? SortBy { get; init; } = "Date";
    public string? SortOrder { get; init; } = "Desc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public record PagedResult<T>(
    List<T> Items,
    int Total,
    int Page,
    int PageSize
);

// Upload DTOs
public record InitUploadRequest(
    [Required] string FileName,
    [Required] int TotalChunks
);

public record InitUploadResponse(Guid UploadId);

public record UploadStatusResponse(
    Guid UploadId,
    List<int> UploadedChunks,
    int TotalChunks
);

public record CompleteUploadRequest(
    [Required] Guid UploadId,
    [Required] string Title,
    string? Description,
    int? CategoryId,
    string? Visibility
);

// Category DTOs
public record CategoryDto(int Id, string Name, string Slug, string? Description, int SortOrder, int VideoCount);
public record CategoryDetailDto(int Id, string Name, string Slug, string? Description, int SortOrder, int VideoCount);
public record CreateCategoryRequest([Required, MaxLength(50)] string Name, [Required, MaxLength(50)] string Slug, string? Description, int? SortOrder);
public record UpdateCategoryRequest([Required, MaxLength(50)] string Name, [Required, MaxLength(50)] string Slug, string? Description, int? SortOrder);

// Batch operation DTOs
public record BatchDeleteRequest([Required] List<Guid> VideoIds);
public record BatchUpdateCategoryRequest([Required] List<Guid> VideoIds, [Required] int CategoryId);

// Admin stats DTOs
public record DashboardStats(
    int TotalVideos,
    int ReadyVideos,
    int PendingVideos,
    int FailedVideos,
    int TotalCategories,
    int TotalUsers,
    long TotalStorageBytes,
    int TotalViewCount,
    List<CategoryStat> CategoryStats
);
public record CategoryStat(int CategoryId, string CategoryName, int VideoCount);
public record StorageUsage(long UsedBytes, int VideoFileCount, int ThumbnailFileCount);

public record DashboardOverview(
    DashboardOverviewCounts Counts,
    DashboardRecentCounts Recent24Hours,
    List<DashboardQualityStat> QualityStats,
    DashboardSourceHealth SourceHealth,
    DashboardStorageBreakdown Storage,
    List<DashboardVideoSummary> RecentFailed,
    List<DashboardVideoSummary> RecentUploads,
    List<DashboardVideoSummary> RecentCompleted,
    List<CategoryStat> CategoryStats,
    SystemMetricsSnapshot SystemMetrics
);

public record DashboardOverviewCounts(
    int TotalVideos,
    int ReadyVideos,
    int PendingVideos,
    int TranscodingVideos,
    int FailedVideos
);

public record DashboardRecentCounts(
    int Uploaded,
    int Completed,
    int Failed
);

public record DashboardQualityStat(string Quality, int DoneCount);

public record DashboardSourceHealth(int ReadyTotal, int Available, int Abnormal);

public record DashboardStorageBreakdown(
    long OriginalBytes,
    long HlsBytes,
    long ThumbnailBytes,
    long TempBytes,
    long TotalBytes
);

public record DashboardVideoSummary(
    Guid Id,
    string Title,
    string Status,
    string? Uploader,
    string? Category,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long FileSize,
    string? ErrorMessage
);

// Transcode DTOs
public record TranscodeProgressDto(Guid VideoId, string Quality, int Percent);

// Admin video status change
public record UpdateVideoStatusRequest([Required] string Status);

// Admin user management
public record AdminCreateUserRequest(
    [Required, MinLength(3), MaxLength(50)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    string? Role
);

public record AdminUpdateUserRequest(
    string? Role,
    string? NewPassword
);

// API Key management
public record CreateApiKeyRequest(
    [Required] string Name,
    Guid? VideoId
);
