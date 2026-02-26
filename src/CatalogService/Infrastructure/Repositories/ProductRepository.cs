using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly CatalogDbContext _db;

    public ProductRepository(CatalogDbContext db) => _db = db;

    public async Task<(IReadOnlyList<Product> Items, int TotalCount)> GetPagedAsync(
        int page, int pageSize, string? sortOrder, string? searchTerm, bool includeInactive = false,
        CancellationToken ct = default)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .AsQueryable();

        if (!includeInactive)
            query = query.Where(p => p.NumberInStock > 0);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Description.ToLower().Contains(term));
        }

        query = sortOrder switch
        {
            "price_asc" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name_desc" => query.OrderByDescending(p => p.Name),
            _ => query.OrderBy(p => p.Name)
        };

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct = default)
        => await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> GetByCategoryIdAsync(int categoryId, int page, int pageSize, CancellationToken ct = default)
        => await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .Where(p => p.CategoryId == categoryId)
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetBySubcategoryIdAsync(int subcategoryId, int page, int pageSize, CancellationToken ct = default)
        => await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .Where(p => p.SubcategoryId == subcategoryId)
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken ct = default)
    {
        var term = query.ToLower();
        return await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .Where(p => p.Name.ToLower().Contains(term) || p.Description.ToLower().Contains(term))
            .OrderBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Product>> GetSpecialOffersAsync(CancellationToken ct = default)
        => await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .Where(p => p.ShowAsSpecialOffer)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Product>> GetFeaturedAsync(CancellationToken ct = default)
        => await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Subcategory)
            .Where(p => p.ShowAtMainPage)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

    public async Task<int> CountByCategoryIdAsync(int categoryId, CancellationToken ct = default)
        => await _db.Products.CountAsync(p => p.CategoryId == categoryId, ct);

    public async Task<int> CountBySubcategoryIdAsync(int subcategoryId, CancellationToken ct = default)
        => await _db.Products.CountAsync(p => p.SubcategoryId == subcategoryId, ct);

    public async Task AddAsync(Product product, CancellationToken ct = default)
    {
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Product product, CancellationToken ct = default)
    {
        _db.Products.Update(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Product product, CancellationToken ct = default)
    {
        _db.Products.Remove(product);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => await _db.Products.AnyAsync(p => p.Id == id, ct);
}
