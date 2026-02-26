using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Categories;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories.Admin;

public class UpdateCategoryEndpointRequest : UpdateCategoryRequest
{
    public int Id { get; set; }
}

/// <summary>PUT /api/catalog/admin/categories/{id} — CAT-019</summary>
public class UpdateCategoryEndpoint : Endpoint<UpdateCategoryEndpointRequest, CategoryAdminResponse>
{
    private readonly ICategoryService _service;

    public UpdateCategoryEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Put("/api/catalog/admin/categories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Categories")
            .WithSummary("Admin: update category (CAT-019)"));
    }

    public override async Task HandleAsync(UpdateCategoryEndpointRequest req, CancellationToken ct)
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
