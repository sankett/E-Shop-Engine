using CartService.Application.Contracts;
using CartService.Models.Requests;
using FastEndpoints;
using FluentValidation;

namespace CartService.Endpoints;

// CART-003: PUT /api/cart/items/{lineId} — update item quantity
public class UpdateCartItemEndpoint(ICartService cartService) : Endpoint<UpdateCartItemRequest>
{
    public override void Configure()
    {
        Put("/api/cart/items/{lineId}");
        Description(d => d.WithTags("Cart"));
    }

    public override async Task HandleAsync(UpdateCartItemRequest req, CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var lineId = Route<int>("lineId");
        var cart   = await cartService.UpdateItemAsync(userId, lineId, req, ct);

        if (cart is null)
            await SendNotFoundAsync(ct);
        else
            await SendOkAsync(cart, ct);
    }
}

public class UpdateCartItemValidator : Validator<UpdateCartItemRequest>
{
    public UpdateCartItemValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
