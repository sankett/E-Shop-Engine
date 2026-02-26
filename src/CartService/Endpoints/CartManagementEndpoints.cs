using CartService.Application.Contracts;
using FastEndpoints;

namespace CartService.Endpoints;

// CART-004: DELETE /api/cart/items/{lineId} — remove single item from cart
public class RemoveCartItemEndpoint(ICartService cartService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/cart/items/{lineId}");
        Description(d => d.WithTags("Cart"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var lineId  = Route<int>("lineId");
        var removed = await cartService.RemoveItemAsync(userId, lineId, ct);

        if (removed)
            await SendNoContentAsync(ct);
        else
            await SendNotFoundAsync(ct);
    }
}

// CART-005: DELETE /api/cart — clear the entire cart
public class ClearCartEndpoint(ICartService cartService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/cart");
        Description(d => d.WithTags("Cart"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var cleared = await cartService.ClearCartAsync(userId, ct);

        if (cleared)
            await SendNoContentAsync(ct);
        else
            await SendNotFoundAsync(ct);
    }
}
