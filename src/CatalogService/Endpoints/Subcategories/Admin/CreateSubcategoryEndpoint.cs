using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Subcategories;
using CatalogService.Models.Responses;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories.Admin;

/// <summary>POST /api/catalog/admin/subcategories — CAT-023</summary>
public class CreateSubcategoryEndpoint : Endpoint<CreateSubcategoryRequest, SubcategoryAdminResponse>
{
    private readonly ISubcategoryService _service;

    public CreateSubcategoryEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Post("/api/catalog/admin/subcategories");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Subcategories")
            .WithSummary("Admin: create new subcategory (CAT-023)"));
    }

    public override async Task HandleAsync(CreateSubcategoryRequest req, CancellationToken ct)
    {
        var subcategory = await _service.CreateAsync(req, ct);
        await SendCreatedAtAsync<GetSubcategoryByIdAdminEndpoint>(
            new { id = subcategory.Id }, subcategory, generateAbsoluteUrl: true, cancellation: ct);
    }
}
