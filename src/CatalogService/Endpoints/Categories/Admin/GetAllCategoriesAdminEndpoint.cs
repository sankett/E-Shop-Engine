using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories.Admin;

/// <summary>GET /api/catalog/admin/categories — CAT-016</summary>
public class GetAllCategoriesAdminEndpoint : EndpointWithoutRequest<IReadOnlyList<CategoryAdminResponse>>
{
    private readonly ICategoryService _service;

    public GetAllCategoriesAdminEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/categories");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Categories")
            .WithSummary("Admin: get all categories (CAT-016)"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var categories = await _service.GetAllForAdminAsync(ct);
        await SendOkAsync(categories, ct);
    }
}
