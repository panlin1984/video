using System.Security.Cryptography;
using System.Text;
using VideoHub.Core.Interfaces;

namespace VideoHub.Infrastructure.Services;

public class StorageService : IStorageService
{
    private readonly string _basePath;
    private readonly string _hlsUrlPrefix;
    private readonly string _thumbnailUrlPrefix;
    private readonly string _signingSecret;

    public StorageService(string basePath, string hlsUrlPrefix = "/hls", string thumbnailUrlPrefix = "/thumbnails", string? signingSecret = null)
    {
        _basePath = basePath;
        _hlsUrlPrefix = hlsUrlPrefix;
        _thumbnailUrlPrefix = thumbnailUrlPrefix;
        _signingSecret = signingSecret ?? "VideoHubDefaultSigningKey";

        Directory.CreateDirectory(Path.Combine(_basePath, "originals"));
        Directory.CreateDirectory(Path.Combine(_basePath, "hls"));
        Directory.CreateDirectory(Path.Combine(_basePath, "thumbnails"));
        Directory.CreateDirectory(Path.Combine(_basePath, "temp"));
    }

    public string GetHlsBasePath(Guid videoId) =>
        Path.Combine(_basePath, "hls", videoId.ToString());

    public string GetOriginalFilePath(Guid videoId, string fileName) =>
        Path.Combine(_basePath, "originals", videoId.ToString(), fileName);

    public string GetThumbnailPath(Guid videoId) =>
        Path.Combine(_basePath, "thumbnails", $"{videoId}.jpg");

    public string GetTempChunkPath(Guid uploadId, int chunkIndex) =>
        Path.Combine(_basePath, "temp", uploadId.ToString(), $"{chunkIndex:D6}");

    public string GetTempUploadDir(Guid uploadId) =>
        Path.Combine(_basePath, "temp", uploadId.ToString());

    public string GetHlsUrl(Guid videoId)
    {
        var baseUrl = $"{_hlsUrlPrefix}/{videoId}/master.m3u8";
        return SignUrl(baseUrl);
    }

    public string GetThumbnailUrl(Guid videoId) =>
        $"{_thumbnailUrlPrefix}/{videoId}.jpg";

    /// <summary>
    /// Append exp+sig query parameters to a URL for time-limited access.
    /// Default expiry: 24 hours.
    /// </summary>
    public string SignUrl(string url, int expireSeconds = 86400)
    {
        var exp = DateTimeOffset.UtcNow.AddSeconds(expireSeconds).ToUnixTimeSeconds();
        var key = Encoding.UTF8.GetBytes(_signingSecret);
        var data = Encoding.UTF8.GetBytes($"{url}|{exp}");
        var sig = Convert.ToHexString(HMACSHA256.HashData(key, data));
        var sep = url.Contains('?') ? '&' : '?';
        return $"{url}{sep}exp={exp}&sig={sig.ToLowerInvariant()}";
    }
}
