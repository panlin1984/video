using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VideoHub.Infrastructure.Data;
using VideoHub.Infrastructure.Services;

namespace VideoHub.Api.Middleware;

public class HlsAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _config;
    private readonly ILogger<HlsAuthMiddleware> _logger;
    private readonly PlayTokenStore _tokenStore;

    public HlsAuthMiddleware(RequestDelegate next, IConfiguration config, ILogger<HlsAuthMiddleware> logger, PlayTokenStore tokenStore)
    {
        _next = next;
        _config = config;
        _logger = logger;
        _tokenStore = tokenStore;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        if (!path.StartsWith("/hls/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        // 1. API Key: ?apikey=xxx
        var apiKey = context.Request.Query["apikey"].FirstOrDefault();
        if (!string.IsNullOrEmpty(apiKey))
        {
            if (await ValidateApiKeyAsync(apiKey, path, context.RequestServices))
            {
                await _next(context);
                return;
            }
        }

        // 1b. Short-lived play token: ?token=xxx (no API key exposure)
        var playToken = context.Request.Query["token"].FirstOrDefault();
        if (!string.IsNullOrEmpty(playToken))
        {
            var entry = _tokenStore.Validate(playToken);
            if (entry != null)
            {
                await _next(context);
                return;
            }
        }

        // 2. JWT token
        string? token = null;
        var authHeader = context.Request.Headers.Authorization.FirstOrDefault();
        if (authHeader != null && authHeader.StartsWith("Bearer "))
            token = authHeader["Bearer ".Length..];
        else if (context.Request.Query.TryGetValue("token", out var queryToken))
            token = queryToken.FirstOrDefault();

        if (!string.IsNullOrEmpty(token) && ValidateToken(token))
        {
            await _next(context);
            return;
        }

        // 3. Signed URL: ?exp=&sig=
        var expStr = context.Request.Query["exp"].FirstOrDefault();
        var sigStr = context.Request.Query["sig"].FirstOrDefault();
        if (!string.IsNullOrEmpty(expStr) && !string.IsNullOrEmpty(sigStr)
            && long.TryParse(expStr, out var exp)
            && exp > DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            if (ValidateSignedUrl(path, expStr, sigStr))
            {
                await _next(context);
                return;
            }
        }

        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Unauthorized");
    }

    private async Task<bool> ValidateApiKeyAsync(string apiKey, string hlsPath, IServiceProvider sp)
    {
        try
        {
            var parts = hlsPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !Guid.TryParse(parts[1], out var videoId))
                return false;

            var scopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var key = await db.ApiKeys
                .FirstOrDefaultAsync(k => k.Key == apiKey && k.IsActive);

            if (key == null) return false;
            if (key.VideoId.HasValue && key.VideoId.Value != videoId) return false;
            return true;
        }
        catch { return false; }
    }

    private bool ValidateToken(string token)
    {
        try
        {
            var secret = _config["Jwt:Secret"] ?? throw new InvalidOperationException();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true, IssuerSigningKey = key,
                ValidateIssuer = true, ValidIssuer = _config["Jwt:Issuer"],
                ValidateAudience = true, ValidAudience = _config["Jwt:Audience"],
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero
            }, out _);
            return true;
        }
        catch { return false; }
    }

    private bool ValidateSignedUrl(string path, string exp, string sig)
    {
        try
        {
            var secret = _config["Jwt:Secret"] ?? throw new InvalidOperationException();
            var key = Encoding.UTF8.GetBytes(secret);
            var data = Encoding.UTF8.GetBytes($"{path}|{exp}");
            var expected = Convert.ToHexString(HMACSHA256.HashData(key, data));
            return string.Equals(sig, expected, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }
}
