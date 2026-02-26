using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories;

public class GetSubcategoriesByCategoryRequest
{
    public int CategoryId { get; set; }
}

/// <summary>GET /api/catalog/categories/{categoryId}/subcategories — CAT-010</summary>
public class GetSubcategoriesByCategoryEndpoint : Endpoint<GetSubcategoriesByCategoryRequest, IReadOnlyList<SubcategoryResponse>>
{
    private readonly ISubcategoryService _service;

    public GetSubcategoriesByCategoryEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/categories/{categoryId}/subcategories");
        AllowAnonymous();
        Description(b => b.WithTags("Subcategories")
            .WithSummary("Get subcategories by category ID — used for admin product form dropdowns (CAT-010)"));
    }

    public override async Task HandleAsync(GetSubcategoriesByCategoryRequest req, CancellationToken ct)
    {
        var subcategories = await _service.GetByCategoryAsync(req.CategoryId, ct);
        await SendOkAsync(subcategories, ct);
    }
}
