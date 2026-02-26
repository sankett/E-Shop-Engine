using CartService.Application.Contracts;
using CartService.Models.Requests;
using FastEndpoints;
using FluentValidation;

namespace CartService.Endpoints;

// CART-002: POST /api/cart/items — add item to cart
public class AddCartItemEndpoint(ICartService cartService) : Endpoint<AddCartItemRequest>
{
    public override void Configure()
    {
        Post("/api/cart/items");
        Description(d => d.WithTags("Cart"));
    }

    public override async Task HandleAsync(AddCartItemRequest req, CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value
                  ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            await SendUnauthorizedAsync(ct);
            return;
        }

        var cart = await cartService.AddItemAsync(userId, req, ct);
        await SendOkAsync(cart, ct);
    }
}

public class AddCartItemValidator : Validator<AddCartItemRequest>
{
    public AddCartItemValidator()
    {
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.ProductName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
