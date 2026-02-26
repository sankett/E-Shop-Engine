using CartService.Application.Contracts;
using FastEndpoints;

namespace CartService.Endpoints;

// CART-001: GET /api/cart — returns the current user's cart
public class GetCartEndpoint(ICartService cartService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/cart");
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

        var cart = await cartService.GetCartAsync(userId, ct);
        if (cart is null)
            await SendNotFoundAsync(ct);
        else
            await SendOkAsync(cart, ct);
    }
}
