using CatalogService.Application.Contracts;
using FastEndpoints;

namespace CatalogService.Endpoints.Subcategories.Admin;

public class DeleteSubcategoryRequest
{
    public int Id { get; set; }
}

/// <summary>DELETE /api/catalog/admin/subcategories/{id} — CAT-025</summary>
public class DeleteSubcategoryEndpoint : Endpoint<DeleteSubcategoryRequest>
{
    private readonly ISubcategoryService _service;

    public DeleteSubcategoryEndpoint(ISubcategoryService service) => _service = service;

    public override void Configure()
    {
        Delete("/api/catalog/admin/subcategories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Subcategories")
            .WithSummary("Admin: delete subcategory (CAT-025)"));
    }

    public override async Task HandleAsync(DeleteSubcategoryRequest req, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(req.Id, ct);
        if (!deleted)
        {
            await SendAsync(
                new { error = "Subcategory cannot be deleted because it has associated products, or it does not exist." },
                statusCode: 409,
                cancellation: ct);
            return;
        }
        await SendNoContentAsync(ct);
    }
}
