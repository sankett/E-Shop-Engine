using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Categories;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories.Admin;

/// <summary>POST /api/catalog/admin/categories — CAT-018</summary>
public class CreateCategoryEndpoint : Endpoint<CreateCategoryRequest, CategoryAdminResponse>
{
    private readonly ICategoryService _service;

    public CreateCategoryEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Post("/api/catalog/admin/categories");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Categories")
            .WithSummary("Admin: create new category (CAT-018)"));
    }

    public override async Task HandleAsync(CreateCategoryRequest req, CancellationToken ct)
    {
        var category = await _service.CreateAsync(req, ct);
        await SendCreatedAtAsync<GetCategoryByIdAdminEndpoint>(
            new { id = category.Id }, category, generateAbsoluteUrl: true, cancellation: ct);
    }
}
