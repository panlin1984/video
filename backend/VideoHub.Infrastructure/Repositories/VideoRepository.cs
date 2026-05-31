using Microsoft.EntityFrameworkCore;
using VideoHub.Core.DTOs;
using VideoHub.Core.Entities;
using VideoHub.Core.Enums;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Infrastructure.Repositories;

public class VideoRepository : IVideoRepository
{
    private readonly AppDbContext _db;
    private readonly IStorageService _storage;

    public VideoRepository(AppDbContext db, IStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<Video?> GetByIdAsync(Guid id)
    {
        return await _db.Videos
            .Include(v => v.User)
            .Include(v => v.Category)
            .Include(v => v.TranscodeTasks)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<PagedResult<VideoListItem>> GetPagedAsync(VideoQueryParams query)
    {
        var q = _db.Videos
            .Include(v => v.User)
            .Include(v => v.Category)
            .AsQueryable();

        // Search (title or description)
        if (!string.IsNullOrWhiteSpace(query.Search))
            q = q.Where(v => v.Title.Contains(query.Search) || v.Description.Contains(query.Search));

        // Category filter
        if (query.CategoryId.HasValue)
            q = q.Where(v => v.CategoryId == query.CategoryId.Value);

        // Status filter
        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<VideoStatus>(query.Status, true, out var status))
            q = q.Where(v => v.Status == status);

        // User filter
        if (query.UserId.HasValue)
            q = q.Where(v => v.UserId == query.UserId.Value);

        // Date range
        if (query.DateFrom.HasValue)
            q = q.Where(v => v.CreatedAt >= query.DateFrom.Value);
        if (query.DateTo.HasValue)
            q = q.Where(v => v.CreatedAt <= query.DateTo.Value.AddDays(1));

        // Duration range (seconds)
        if (query.DurationMin.HasValue)
            q = q.Where(v => v.Duration >= query.DurationMin.Value);
        if (query.DurationMax.HasValue)
            q = q.Where(v => v.Duration <= query.DurationMax.Value);

        // View count range
        if (query.ViewCountMin.HasValue)
            q = q.Where(v => v.ViewCount >= query.ViewCountMin.Value);
        if (query.ViewCountMax.HasValue)
            q = q.Where(v => v.ViewCount <= query.ViewCountMax.Value);

        // Sorting
        var sortBy = (query.SortBy ?? "Date").ToLowerInvariant();
        var isDesc = (query.SortOrder ?? "Desc").ToLowerInvariant() != "asc";

        q = sortBy switch
        {
            "title" => isDesc ? q.OrderByDescending(v => v.Title) : q.OrderBy(v => v.Title),
            "views" or "viewcount" => isDesc ? q.OrderByDescending(v => v.ViewCount) : q.OrderBy(v => v.ViewCount),
            "duration" => isDesc ? q.OrderByDescending(v => v.Duration) : q.OrderBy(v => v.Duration),
            _ => isDesc ? q.OrderByDescending(v => v.CreatedAt) : q.OrderBy(v => v.CreatedAt),
        };

        var total = await q.CountAsync();

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(v => new VideoListItem(
                v.Id,
                v.Title,
                v.ThumbnailPath != null ? _storage.GetThumbnailUrl(v.Id) : null,
                v.Duration,
                v.ViewCount,
                v.Status.ToString(),
                v.User.Username,
                v.Category != null ? v.Category.Name : null,
                v.CreatedAt,
                v.FileSize,
                v.StoragePath,
                v.HlsBasePath,
                v.UserId,
                v.OriginalFileName,
                v.UpdatedAt,
                v.Visibility.ToString()
            ))
            .ToListAsync();

        return new PagedResult<VideoListItem>(items, total, query.Page, query.PageSize);
    }

    public async Task<Video> AddAsync(Video video)
    {
        _db.Videos.Add(video);
        await _db.SaveChangesAsync();
        return video;
    }

    public async Task UpdateAsync(Video video)
    {
        video.UpdatedAt = DateTime.UtcNow;
        _db.Videos.Update(video);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video != null)
        {
            _db.Videos.Remove(video);
            await _db.SaveChangesAsync();
        }
    }
}
