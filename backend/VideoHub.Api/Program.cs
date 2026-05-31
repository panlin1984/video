using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using VideoHub.Api;
using VideoHub.Api.Hubs;
using VideoHub.Api.Middleware;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;
using VideoHub.Infrastructure.Repositories;
using VideoHub.Infrastructure.Services;

// Workaround for sandbox: resolve missing assemblies from output directory
AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
{
    var assemblyName = new AssemblyName(args.Name).Name + ".dll";
    var path = Path.Combine(AppContext.BaseDirectory, assemblyName);
    if (File.Exists(path))
        return Assembly.LoadFrom(path);
    return null;
};

var builder = WebApplication.CreateBuilder(args);

// Kestrel request size limit (for large file uploads)
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 15L * 1024 * 1024; // 15MB per chunk (form overhead)
});

// Form options (multipart body limit per chunk)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 12L * 1024 * 1024; // 12MB (10MB chunk + form overhead)
    options.ValueLengthLimit = 1024 * 1024; // 1MB for individual form values
});

// Database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Storage
var storagePath = builder.Configuration["Storage:BasePath"] ?? "D:\\VideoStorage";
var hlsPrefix = builder.Configuration["Storage:HlsUrlPrefix"] ?? "/hls";
var thumbPrefix = builder.Configuration["Storage:ThumbnailUrlPrefix"] ?? "/thumbnails";
builder.Services.AddSingleton<IStorageService>(new StorageService(storagePath, hlsPrefix, thumbPrefix, builder.Configuration["Jwt:Secret"]));

// Transcode queue (singleton, shared across scopes)
builder.Services.AddSingleton<TranscodeQueue>();

// System monitor
builder.Services.AddSingleton<SystemMonitorService>();
builder.Services.AddSingleton<ISystemMonitor>(sp => sp.GetRequiredService<SystemMonitorService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<SystemMonitorService>());

// Settings service (singleton with in-memory cache)
builder.Services.AddSingleton<ISettingsService, SettingsService>();

// Play token store (singleton, in-memory)
builder.Services.AddSingleton<PlayTokenStore>();

// SignalR progress notifier
builder.Services.AddScoped<ITranscodeProgressNotifier, SignalRProgressNotifier>();

// TranscodeService (scoped, created per job — reads encoder mode from settings dynamically)
var ffmpegPath = builder.Configuration["FFmpeg:ExePath"] ?? "C:\\ffmpeg\\bin\\ffmpeg.exe";

builder.Services.AddScoped<ITranscodeService>(sp =>
{
    var db = sp.GetRequiredService<AppDbContext>();
    var storage = sp.GetRequiredService<IStorageService>();
    var queue = sp.GetRequiredService<TranscodeQueue>();
    var notifier = sp.GetRequiredService<ITranscodeProgressNotifier>();
    var svcLogger = sp.GetRequiredService<ILogger<TranscodeService>>();
    var settingsService = sp.GetRequiredService<ISettingsService>();
    return new TranscodeService(db, storage, queue, notifier, ffmpegPath, svcLogger, settingsService);
});

// Background worker — reads concurrency from appsettings.json (restart needed for changes)
var maxJobsStr = builder.Configuration["FFmpeg:MaxConcurrentJobs"] ?? "2";
int maxJobs = int.TryParse(maxJobsStr, out var mj) ? mj : 2;

builder.Services.AddHostedService(sp => new TranscodeWorker(
    sp.GetRequiredService<IServiceScopeFactory>(),
    sp.GetRequiredService<TranscodeQueue>(),
    sp.GetRequiredService<ILogger<TranscodeWorker>>(),
    maxJobs
));

// Repositories & Services
builder.Services.AddScoped<IVideoRepository, VideoRepository>();
builder.Services.AddScoped<IChunkUploadRepository, ChunkUploadRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Expired upload cleanup (runs every hour, cleans uploads older than 24h)
builder.Services.AddHostedService<ExpiredUploadCleanupService>();

// JWT Authentication
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? throw new InvalidOperationException("JWT Secret not configured");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        // Allow token in query string for SignalR
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.PropertyNamingPolicy = null);

// CORS for Vue dev server
builder.Services.AddCors(options =>
{
    options.AddPolicy("DevPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000", "http://localhost:18879")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();

    });
});

var app = builder.Build();

// Auto-migrate on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Ensure database and tables are created (no EF migrations needed)
    await db.Database.EnsureCreatedAsync();

    // Create SystemSettings table if missing (added after initial DB creation)
    await db.Database.ExecuteSqlRawAsync(@"
        IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='SystemSettings' AND xtype='U')
        BEGIN
            CREATE TABLE [SystemSettings] (
                [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                [Key] NVARCHAR(100) NOT NULL,
                [Value] NVARCHAR(MAX) NOT NULL,
                [UpdatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
            );
            CREATE UNIQUE INDEX [IX_SystemSettings_Key] ON [SystemSettings]([Key]);
        END
    ");

    // Add Visibility + EncryptionKey columns to Videos table (added after initial DB creation)
    await db.Database.ExecuteSqlRawAsync(@"
        IF NOT EXISTS (SELECT * FROM sys.columns WHERE Name='Visibility' AND object_id=OBJECT_ID('Videos'))
            ALTER TABLE [Videos] ADD [Visibility] INT NOT NULL DEFAULT 0;
        IF NOT EXISTS (SELECT * FROM sys.columns WHERE Name='EncryptionKey' AND object_id=OBJECT_ID('Videos'))
            ALTER TABLE [Videos] ADD [EncryptionKey] NVARCHAR(100) NULL;
    ");

    // Create ApiKeys table if missing
    await db.Database.ExecuteSqlRawAsync(@"
        IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ApiKeys' AND xtype='U')
        BEGIN
            CREATE TABLE [ApiKeys] (
                [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                [Key] NVARCHAR(64) NOT NULL,
                [Name] NVARCHAR(100) NOT NULL,
                [VideoId] UNIQUEIDENTIFIER NULL,
                [IsActive] BIT NOT NULL DEFAULT 1,
                [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE()
            );
            CREATE UNIQUE INDEX [IX_ApiKeys_Key] ON [ApiKeys]([Key]);
        END
    ");
}

if (app.Environment.IsDevelopment())
{
    app.UseCors("DevPolicy");
}

// HLS auth middleware (before static files)
app.UseMiddleware<HlsAuthMiddleware>();

// Serve HLS files
var hlsPhysicalPath = Path.Combine(storagePath, "hls");
Directory.CreateDirectory(hlsPhysicalPath);
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
contentTypeProvider.Mappings[".ts"] = "video/mp2t";
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(hlsPhysicalPath),
    RequestPath = "/hls",
    ContentTypeProvider = contentTypeProvider
});

// Serve thumbnails
var thumbPhysicalPath = Path.Combine(storagePath, "thumbnails");
Directory.CreateDirectory(thumbPhysicalPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(thumbPhysicalPath),
    RequestPath = "/thumbnails"
});

// Vue SPA static files
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TranscodeHub>("/hubs/transcode");

// SPA fallback
app.MapFallbackToFile("index.html");

app.Run();
