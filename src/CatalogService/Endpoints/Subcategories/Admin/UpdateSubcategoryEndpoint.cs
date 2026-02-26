using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Subcategories;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories.Admin;

public class UpdateSubcategoryEndpointRequest : UpdateSubcategoryRequest
{
    public int Id { get; set; }
}

/// <summary>PUT /api/catalog/admin/subcategories/{id} — CAT-024</summary>
public class UpdateSubcategoryEndpoint : Endpoint<UpdateSubcategoryEndpointRequest, SubcategoryAdminResponse>
{
    private readonly ISubcategoryService _service;

    public UpdateSubcategoryEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Put("/api/catalog/admin/subcategories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Subcategories")
            .WithSummary("Admin: update subcategory (CAT-024)"));
    }

    public override async Task HandleAsync(UpdateSubcategoryEndpointRequest req, CancellationToken ct)
    {
        var updated = await _service.UpdateAsync(req.Id, req, ct);
        if (updated is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(updated, ct);
    }
}
