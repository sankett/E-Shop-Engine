using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories;

/// <summary>GET /api/catalog/categories — CAT-009 nav tree</summary>
public class GetCategoryTreeEndpoint : EndpointWithoutRequest<IReadOnlyList<CategoryResponse>>
{
    private readonly ICategoryService _service;

    public GetCategoryTreeEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/categories");
        AllowAnonymous();
        Description(b => b.WithTags("Categories")
            .WithSummary("Get category navigation tree with subcategories (CAT-009)"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var tree = await _service.GetTreeAsync(ct);
        await SendOkAsync(tree, ct);
    }
}
