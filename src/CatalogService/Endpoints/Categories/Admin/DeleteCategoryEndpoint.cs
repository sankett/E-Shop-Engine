using CatalogService.Application.Contracts;
using FastEndpoints;

namespace CatalogService.Endpoints.Categories.Admin;

public class DeleteCategoryRequest
{
    public int Id { get; set; }
}

/// <summary>DELETE /api/catalog/admin/categories/{id} — CAT-020</summary>
public class DeleteCategoryEndpoint : Endpoint<DeleteCategoryRequest>
{
    private readonly ICategoryService _service;

    public DeleteCategoryEndpoint(ICategoryService service) => _service = service;

    public override void Configure()
    {
        Delete("/api/catalog/admin/categories/{id}");
        Roles("Administrators", "Staff");
        Description(b => b.WithTags("Admin - Categories")
            .WithSummary("Admin: delete category (CAT-020)"));
    }

    public override async Task HandleAsync(DeleteCategoryRequest req, CancellationToken ct)
    {
        var deleted = await _service.DeleteAsync(req.Id, ct);
        if (!deleted)
        {
            // false means either not found or has products — return 409 if it exists with products
            await SendAsync(
                new { error = "Category cannot be deleted because it has associated products, or it does not exist." },
                statusCode: 409,
                cancellation: ct);
            return;
        }
        await SendNoContentAsync(ct);
    }
}
