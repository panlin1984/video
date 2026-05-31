using System.Collections.Concurrent;

namespace VideoHub.Infrastructure.Services;

/// <summary>
/// In-memory store for short-lived play tokens.
/// IMS generates a token server-side, VideoHub validates it.
/// The real API key is never exposed to the browser.
/// </summary>
public class PlayTokenStore
{
    private readonly ConcurrentDictionary<string, TokenEntry> _tokens = new();
    private readonly Timer _cleanupTimer;

    public PlayTokenStore()
    {
        _cleanupTimer = new Timer(CleanupExpired, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    /// <summary>Register a token linked to an API key. Returns the token string.</summary>
    public string Register(string apiKey, Guid videoId, int expiryMinutes = 30)
    {
        var token = Guid.NewGuid().ToString("N");
        _tokens[token] = new TokenEntry(apiKey, videoId, DateTime.UtcNow.AddMinutes(expiryMinutes));
        return token;
    }

    /// <summary>Validate a token and return the associated entry, or null if invalid/expired.</summary>
    public TokenEntry? Validate(string token)
    {
        if (_tokens.TryGetValue(token, out var entry) && entry.ExpiresAt > DateTime.UtcNow)
            return entry;
        _tokens.TryRemove(token, out TokenEntry _);
        return null;
    }

    private void CleanupExpired(object? _)
    {
        var now = DateTime.UtcNow;
        foreach (var kv in _tokens)
        {
            if (kv.Value.ExpiresAt <= now)
                _tokens.TryRemove(kv.Key, out TokenEntry _);
        }
    }

    public record TokenEntry(string ApiKey, Guid VideoId, DateTime ExpiresAt);
}
