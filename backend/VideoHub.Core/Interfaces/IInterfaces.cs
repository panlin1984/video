using VideoHub.Core.DTOs;
using VideoHub.Core.Entities;

namespace VideoHub.Core.Interfaces;

public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(Guid id);
    Task<PagedResult<VideoListItem>> GetPagedAsync(VideoQueryParams query);
    Task<Video> AddAsync(Video video);
    Task UpdateAsync(Video video);
    Task DeleteAsync(Guid id);
}

public interface ITranscodeService
{
    Task EnqueueAsync(Guid videoId);
    Task<bool> TranscodeVideoAsync(Guid videoId, CancellationToken cancellationToken = default);
    Task GenerateThumbnailAsync(Guid videoId);
    Task RetryAsync(Guid videoId);
}

public interface IAuthService
{
    Task<AuthResponse?> RegisterAsync(RegisterRequest request);
    Task<AuthResponse?> LoginAsync(LoginRequest request);
    Task<AuthResponse?> RefreshTokenAsync(string refreshToken);
    Task<bool> RevokeTokenAsync(string refreshToken);
    Task<string> HashPasswordAsync(string password);
}

public interface IStorageService
{
    string GetHlsBasePath(Guid videoId);
    string GetOriginalFilePath(Guid videoId, string fileName);
    string GetThumbnailPath(Guid videoId);
    string GetTempChunkPath(Guid uploadId, int chunkIndex);
    string GetTempUploadDir(Guid uploadId);
    string GetHlsUrl(Guid videoId);
    string GetThumbnailUrl(Guid videoId);
    string SignUrl(string url, int expireSeconds = 86400);
}

public interface IChunkUploadRepository
{
    Task<ChunkUpload?> GetByIdAsync(Guid uploadId);
    Task<ChunkUpload> CreateAsync(ChunkUpload upload);
    Task AddChunkIndexAsync(Guid uploadId, int chunkIndex);
    Task DeleteAsync(Guid uploadId);
    Task<List<ChunkUpload>> GetExpiredAsync(TimeSpan olderThan);
}
