using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly CatalogDbContext _db;

    public CategoryRepository(CatalogDbContext db) => _db = db;

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct = default)
        => await _db.Categories
            .Include(c => c.Products)
            .Include(c => c.Subcategories)
                .ThenInclude(s => s.Products)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Category>> GetTreeAsync(CancellationToken ct = default)
        => await _db.Categories
            .Include(c => c.Subcategories)
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<Category?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Categories
            .Include(c => c.Products)
            .Include(c => c.Subcategories)
                .ThenInclude(s => s.Products)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task AddAsync(Category category, CancellationToken ct = default)
    {
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Category category, CancellationToken ct = default)
    {
        _db.Categories.Update(category);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Category category, CancellationToken ct = default)
    {
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => await _db.Categories.AnyAsync(c => c.Id == id, ct);

    public async Task<bool> HasProductsAsync(int id, CancellationToken ct = default)
        => await _db.Products.AnyAsync(p => p.CategoryId == id, ct);
}
