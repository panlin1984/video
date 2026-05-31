using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VideoHub.Core.DTOs;
using VideoHub.Core.Entities;
using VideoHub.Core.Interfaces;
using VideoHub.Infrastructure.Data;

namespace VideoHub.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public CategoriesController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Get all categories (ordered by SortOrder)
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetCategories()
    {
        var categories = await _db.Categories
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id, c.Name, c.Slug, c.Description, c.SortOrder,
                c.Videos.Count
            ))
            .ToListAsync();
        return Ok(categories);
    }

    /// <summary>
    /// Get single category detail with video count
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryDetailDto>> GetCategory(int id)
    {
        var category = await _db.Categories
            .Where(c => c.Id == id)
            .Select(c => new CategoryDetailDto(
                c.Id, c.Name, c.Slug, c.Description, c.SortOrder,
                c.Videos.Count
            ))
            .FirstOrDefaultAsync();

        if (category == null) return NotFound(new { message = "分类不存在" });
        return Ok(category);
    }

    /// <summary>
    /// Create a new category (Admin only)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDetailDto>> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        if (await _db.Categories.AnyAsync(c => c.Slug == request.Slug))
            return Conflict(new { message = "Slug 已存在" });

        var category = new Category
        {
            Name = request.Name,
            Slug = request.Slug,
            Description = request.Description,
            SortOrder = request.SortOrder ?? 0
        };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return Ok(new CategoryDetailDto(category.Id, category.Name, category.Slug, category.Description, category.SortOrder, 0));
    }

    /// <summary>
    /// Update a category (Admin only)
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDetailDto>> UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound(new { message = "分类不存在" });

        // Check slug uniqueness (exclude current category)
        if (await _db.Categories.AnyAsync(c => c.Slug == request.Slug && c.Id != id))
            return Conflict(new { message = "Slug 已存在" });

        category.Name = request.Name;
        category.Slug = request.Slug;
        category.Description = request.Description;
        category.SortOrder = request.SortOrder ?? 0;

        await _db.SaveChangesAsync();

        var videoCount = await _db.Videos.CountAsync(v => v.CategoryId == id);
        return Ok(new CategoryDetailDto(category.Id, category.Name, category.Slug, category.Description, category.SortOrder, videoCount));
    }

    /// <summary>
    /// Delete a category (Admin only)
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return NotFound(new { message = "分类不存在" });

        // Videos with this category will have CategoryId set to NULL (configured in DbContext)
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return Ok(new { message = "删除成功" });
    }
}
