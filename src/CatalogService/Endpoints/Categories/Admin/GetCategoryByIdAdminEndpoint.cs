using CatalogService.Application.Contracts;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories.Admin;

public class GetCategoryByIdAdminRequest
{
    public int Id { get; set; }
}

/// <summary>GET /api/catalog/admin/categories/{id} — CAT-017</summary>
public class GetCategoryByIdAdminEndpoint : Endpoint<GetCategoryByIdAdminRequest, CategoryAdminResponse>
{
    private readonly ICategoryService _service;

    public GetCategoryByIdAdminEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/admin/categories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Categories")
            .WithSummary("Admin: get category by ID (CAT-017)"));
    }

    public override async Task HandleAsync(GetCategoryByIdAdminRequest req, CancellationToken ct)
    {
        var category = await _service.GetByIdAsync(req.Id, ct);
        if (category is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }
        await SendOkAsync(category, ct);
    }
}
