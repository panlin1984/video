using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VideoHub.Core.Entities;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Infrastructure.Repositories;

public class ChunkUploadRepository : IChunkUploadRepository
{
    private readonly AppDbContext _db;

    public ChunkUploadRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ChunkUpload?> GetByIdAsync(Guid uploadId)
    {
        return await _db.ChunkUploads.FindAsync(uploadId);
    }

    public async Task<ChunkUpload> CreateAsync(ChunkUpload upload)
    {
        _db.ChunkUploads.Add(upload);
        await _db.SaveChangesAsync();
        return upload;
    }

    public async Task AddChunkIndexAsync(Guid uploadId, int chunkIndex)
    {
        // Retry loop to handle concurrent write conflicts
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                var upload = await _db.ChunkUploads.FindAsync(uploadId);
                if (upload == null) return;

                var uploadedChunks = JsonSerializer.Deserialize<List<int>>(upload.UploadedChunks) ?? new List<int>();
                if (uploadedChunks.Contains(chunkIndex))
                    return; // Already recorded

                uploadedChunks.Add(chunkIndex);
                var newJson = JsonSerializer.Serialize(uploadedChunks);
                upload.UploadedChunks = newJson;

                try
                {
                    await _db.SaveChangesAsync();
                    return; // Success
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Another request modified the row — reload and retry
                    _db.Entry(upload).State = EntityState.Detached;
                    await Task.Delay(50 * (attempt + 1));
                    continue;
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (attempt == 4) throw;
                await Task.Delay(50 * (attempt + 1));
            }
        }
    }

    public async Task DeleteAsync(Guid uploadId)
    {
        var upload = await _db.ChunkUploads.FindAsync(uploadId);
        if (upload != null)
        {
            _db.ChunkUploads.Remove(upload);
            await _db.SaveChangesAsync();
        }
    }

    public async Task<List<ChunkUpload>> GetExpiredAsync(TimeSpan olderThan)
    {
        var cutoff = DateTime.UtcNow.Subtract(olderThan);
        return await _db.ChunkUploads
            .Where(u => u.CreatedAt < cutoff)
            .ToListAsync();
    }
}
