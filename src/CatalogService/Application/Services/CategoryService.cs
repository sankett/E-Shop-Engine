using CatalogService.Application.Contracts;
using CatalogService.Domain.Entities;
using CatalogService.Models.Requests.Categories;
using CatalogService.Models.Responses;
using Mapster;

namespace CatalogService.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;

    public CategoryService(ICategoryRepository categories) => _categories = categories;

    public async Task<IReadOnlyList<CategoryResponse>> GetTreeAsync(CancellationToken ct = default)
    {
        var categories = await _categories.GetTreeAsync(ct);
        return categories.Adapt<List<CategoryResponse>>();
    }

    public async Task<IReadOnlyList<CategoryAdminResponse>> GetAllForAdminAsync(CancellationToken ct = default)
    {
        var categories = await _categories.GetAllAsync(ct);
        return categories.Adapt<List<CategoryAdminResponse>>();
    }

    public async Task<CategoryAdminResponse?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var category = await _categories.GetByIdAsync(id, ct);
        return category?.Adapt<CategoryAdminResponse>();
    }

    public async Task<CategoryAdminResponse> CreateAsync(CreateCategoryRequest request, CancellationToken ct = default)
    {
        var category = new Category
        {
            Name = request.Name,
            Description = request.Description
        };

        await _categories.AddAsync(category, ct);
        var created = await _categories.GetByIdAsync(category.Id, ct);
        return created!.Adapt<CategoryAdminResponse>();
    }

    public async Task<CategoryAdminResponse?> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken ct = default)
    {
        var category = await _categories.GetByIdAsync(id, ct);
        if (category is null) return null;

        category.Name = request.Name;
        category.Description = request.Description;

        await _categories.UpdateAsync(category, ct);
        return category.Adapt<CategoryAdminResponse>();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var hasProducts = await _categories.HasProductsAsync(id, ct);
        if (hasProducts) return false;   // caller converts to 409

        var category = await _categories.GetByIdAsync(id, ct);
        if (category is null) return false;

        await _categories.DeleteAsync(category, ct);
        return true;
    }
}
