using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories.Admin;

/// <summary>GET /api/catalog/admin/subcategories — CAT-021</summary>
public class GetAllSubcategoriesAdminEndpoint : EndpointWithoutRequest<IReadOnlyList<SubcategoryAdminResponse>>
{
    private readonly ISubcategoryService _service;

    public GetAllSubcategoriesAdminEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/subcategories");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Subcategories")
            .WithSummary("Admin: get all subcategories (CAT-021)"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var subcategories = await _service.GetAllForAdminAsync(ct);
        await SendOkAsync(subcategories, ct);
    }
}
