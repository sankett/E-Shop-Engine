using CatalogService.Application.Contracts;
using FastEndpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace CatalogService.Endpoints.Products;

public class GetProductImageRequest
{
    public int Id { get; set; }
}

/// <summary>GET /api/catalog/products/{id}/image — CAT-006</summary>
public class GetProductImageEndpoint : Endpoint<GetProductImageRequest>
{
    private readonly IProductService _service;

    public GetProductImageEndpoint(IProductService service) => _service = service;

    public override void Configure()
    {
        Get("/api/catalog/products/{id}/image");
        AllowAnonymous();
        Description(b => b.WithTags("Products")
            .WithSummary("Get product image binary by ID (CAT-006)"));
    }

    public override async Task HandleAsync(GetProductImageRequest req, CancellationToken ct)
    {
        var image = await _service.GetImageAsync(req.Id, ct);
        if (image is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        HttpContext.Response.Headers[HeaderNames.CacheControl] = "public, max-age=3600";
        await SendBytesAsync(image.Value.Data, contentType: image.Value.MimeType, cancellation: ct);
    }
}
