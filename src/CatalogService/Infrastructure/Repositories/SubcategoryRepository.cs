using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure.Repositories;

public class SubcategoryRepository : ISubcategoryRepository
{
    private readonly CatalogDbContext _db;

    public SubcategoryRepository(CatalogDbContext db) => _db = db;

    public async Task<IReadOnlyList<Subcategory>> GetAllAsync(CancellationToken ct = default)
        => await _db.Subcategories
            .Include(s => s.Category)
            .Include(s => s.Products)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Subcategory>> GetByCategoryIdAsync(int categoryId, CancellationToken ct = default)
        => await _db.Subcategories
            .Include(s => s.Category)
            .Where(s => s.CategoryId == categoryId)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

    public async Task<Subcategory?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Subcategories
            .Include(s => s.Category)
            .Include(s => s.Products)
            .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task AddAsync(Subcategory subcategory, CancellationToken ct = default)
    {
        _db.Subcategories.Add(subcategory);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Subcategory subcategory, CancellationToken ct = default)
    {
        _db.Subcategories.Update(subcategory);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Subcategory subcategory, CancellationToken ct = default)
    {
        _db.Subcategories.Remove(subcategory);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => await _db.Subcategories.AnyAsync(s => s.Id == id, ct);

    public async Task<bool> HasProductsAsync(int id, CancellationToken ct = default)
        => await _db.Products.AnyAsync(p => p.SubcategoryId == id, ct);
}
