using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Models.Requests.Subcategories;
using CatalogService.Models.Responses;
using Mapster;

namespace CatalogService.Application.Services;

public class SubcategoryService : ISubcategoryService
{
    private readonly ISubcategoryRepository _subcategories;
    private readonly ICategoryRepository _categories;

    public SubcategoryService(ISubcategoryRepository subcategories, ICategoryRepository categories)
    {
        _subcategories = subcategories;
        _categories = categories;
    }

    public async Task<IReadOnlyList<SubcategoryResponse>> GetByCategoryAsync(int categoryId, CancellationToken ct = default)
    {
        var subcategories = await _subcategories.GetByCategoryIdAsync(categoryId, ct);
        return subcategories.Adapt<List<SubcategoryResponse>>();
    }

    public async Task<IReadOnlyList<SubcategoryAdminResponse>> GetAllForAdminAsync(CancellationToken ct = default)
    {
        var subcategories = await _subcategories.GetAllAsync(ct);
        return subcategories.Adapt<List<SubcategoryAdminResponse>>();
    }

    public async Task<SubcategoryAdminResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var subcategory = await _subcategories.GetByIdAsync(id, ct);
        return subcategory?.Adapt<SubcategoryAdminResponse>();
    }

    public async Task<SubcategoryAdminResponse> CreateAsync(CreateSubcategoryRequest request, CancellationToken ct = default)
    {
        var subcategory = new Subcategory
        {
            Name = request.Name,
            Description = request.Description,
            CategoryId = request.CategoryId
        };

        await _subcategories.AddAsync(subcategory, ct);
        var created = await _subcategories.GetByIdAsync(subcategory.Id, ct);
        return created!.Adapt<SubcategoryAdminResponse>();
    }

    public async Task<SubcategoryAdminResponse?> UpdateAsync(int id, UpdateSubcategoryRequest request, CancellationToken ct = default)
    {
        var subcategory = await _subcategories.GetByIdAsync(id, ct);
        if (subcategory is null) return null;

        subcategory.Name = request.Name;
        subcategory.Description = request.Description;
        subcategory.CategoryId = request.CategoryId;

        await _subcategories.UpdateAsync(subcategory, ct);

        var updated = await _subcategories.GetByIdAsync(id, ct);
        return updated!.Adapt<SubcategoryAdminResponse>();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var hasProducts = await _subcategories.HasProductsAsync(id, ct);
        if (hasProducts) return false;  // caller converts to 409

        var subcategory = await _subcategories.GetByIdAsync(id, ct);
        if (subcategory is null) return false;

        await _subcategories.DeleteAsync(subcategory, ct);
        return true;
    }
}
