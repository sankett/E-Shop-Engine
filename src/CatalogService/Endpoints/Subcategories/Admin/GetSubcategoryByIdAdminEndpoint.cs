using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories.Admin;

public class GetSubcategoryByIdAdminRequest
{
    public int Id { get; set; }
}

/// <summary>GET /api/catalog/admin/subcategories/{id} — CAT-022</summary>
public class GetSubcategoryByIdAdminEndpoint : Endpoint<GetSubcategoryByIdAdminRequest, SubcategoryAdminResponse>
{
    private readonly ISubcategoryService _service;

    public GetSubcategoryByIdAdminEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/subcategories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Subcategories")
            .WithSummary("Admin: get subcategory by ID (CAT-022)"));
    }

    public override async Task HandleAsync(GetSubcategoryByIdAdminRequest req, CancellationToken ct)
    {
        var subcategory = await _service.GetByIdAsync(req.Id, ct);
        if (subcategory is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(subcategory, ct);
    }
}
