using Microsoft.EntityFrameworkCore;
using VideoHub.Core.Entities;

namespace VideoHub.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Video> Videos => Set<Video>();
    public DbSet<TranscodeTask> TranscodeTasks => Set<TranscodeTask>();
    public DbSet<ChunkUpload> ChunkUploads => Set<ChunkUpload>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<ApiKey> ApiKeys => Set<ApiKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(e =>
        {
            e.HasKey(u => u.Id);
            e.Property(u => u.Username).HasMaxLength(50).IsRequired();
            e.Property(u => u.Email).HasMaxLength(200).IsRequired();
            e.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
            e.Property(u => u.Role).HasMaxLength(20).IsRequired();
            e.HasIndex(u => u.Username).IsUnique();
            e.HasIndex(u => u.Email).IsUnique();
        });

        // Category
        modelBuilder.Entity<Category>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(50).IsRequired();
            e.Property(c => c.Slug).HasMaxLength(50).IsRequired();
            e.Property(c => c.Description).HasMaxLength(200);
            e.HasIndex(c => c.Slug).IsUnique();
        });

        // Video
        modelBuilder.Entity<Video>(e =>
        {
            e.HasKey(v => v.Id);
            e.Property(v => v.Title).HasMaxLength(200).IsRequired();
            e.Property(v => v.StoragePath).HasMaxLength(1000);
            e.Property(v => v.HlsBasePath).HasMaxLength(1000);
            e.Property(v => v.ThumbnailPath).HasMaxLength(1000);
            e.Property(v => v.OriginalFileName).HasMaxLength(500);
            e.Property(v => v.FileSize).IsRequired();
            e.HasOne(v => v.User).WithMany(u => u.Videos).HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(v => v.Category).WithMany(c => c.Videos).HasForeignKey(v => v.CategoryId).OnDelete(DeleteBehavior.SetNull);
        });

        // TranscodeTask
        modelBuilder.Entity<TranscodeTask>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Quality).HasMaxLength(10).IsRequired();
            e.HasOne(t => t.Video).WithMany(v => v.TranscodeTasks).HasForeignKey(t => t.VideoId).OnDelete(DeleteBehavior.Cascade);
        });

        // ChunkUpload
        modelBuilder.Entity<ChunkUpload>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.FileName).HasMaxLength(500).IsRequired();
            e.Property(c => c.TempPath).HasMaxLength(1000);
            e.HasOne(c => c.User).WithMany(u => u.ChunkUploads).HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.RowVersion).IsRowVersion().IsConcurrencyToken();
        });

        // RefreshToken
        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasKey(r => r.Id);
            e.Property(r => r.Token).HasMaxLength(500).IsRequired();
            e.HasOne(r => r.User).WithMany(u => u.RefreshTokens).HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        // SystemSetting
        modelBuilder.Entity<SystemSetting>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Key).HasMaxLength(100).IsRequired();
            e.Property(s => s.Value).IsRequired();
            e.HasIndex(s => s.Key).IsUnique();
        });

        // ApiKey
        modelBuilder.Entity<ApiKey>(e =>
        {
            e.HasKey(a => a.Id);
            e.Property(a => a.Key).HasMaxLength(64).IsRequired();
            e.Property(a => a.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(a => a.Key).IsUnique();
        });
    }
}
