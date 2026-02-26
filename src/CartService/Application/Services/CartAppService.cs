using CartService.Application.Contracts;
using CartService.Domain.Entities;
using CartService.Models.Requests;
using CartService.Models.Responses;

namespace CartService.Application.Services;

public class CartAppService(ICartRepository repo) : ICartService
{
    public async Task<CartResponse?> GetCartAsync(string userId, CancellationToken ct = default)
    {
        var cart = await repo.GetByUserIdAsync(userId, ct);
        return cart is null ? null : MapCart(cart);
    }

    public async Task<CartResponse> AddItemAsync(string userId, AddCartItemRequest request, CancellationToken ct = default)
    {
        var cart = await repo.GetByUserIdAsync(userId, ct);

        if (cart is null)
        {
            cart = new Cart
            {
                UserId    = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            cart.Lines.Add(new CartLine
            {
                ProductId    = request.ProductId,
                ProductName  = request.ProductName,
                CatalogNumber = request.CatalogNumber,
                UnitPrice    = request.UnitPrice,
                Quantity     = request.Quantity
            });
            await repo.CreateAsync(cart, ct);
        }
        else
        {
            var existing = cart.Lines.FirstOrDefault(l => l.ProductId == request.ProductId);
            if (existing is not null)
            {
                existing.Quantity  += request.Quantity;
                existing.UnitPrice  = request.UnitPrice; // use latest price
            }
            else
            {
                cart.Lines.Add(new CartLine
                {
                    ProductId    = request.ProductId,
                    ProductName  = request.ProductName,
                    CatalogNumber = request.CatalogNumber,
                    UnitPrice    = request.UnitPrice,
                    Quantity     = request.Quantity
                });
            }
            cart.UpdatedAt = DateTime.UtcNow;
            await repo.UpdateAsync(cart, ct);
        }

        return MapCart(cart);
    }

    public async Task<CartResponse?> UpdateItemAsync(string userId, int lineId, UpdateCartItemRequest request, CancellationToken ct = default)
    {
        var cart = await repo.GetByUserIdAsync(userId, ct);
        if (cart is null) return null;

        var line = cart.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line is null) return null;

        line.Quantity  = request.Quantity;
        cart.UpdatedAt = DateTime.UtcNow;
        await repo.UpdateAsync(cart, ct);
        return MapCart(cart);
    }

    public async Task<bool> RemoveItemAsync(string userId, int lineId, CancellationToken ct = default)
    {
        var cart = await repo.GetByUserIdAsync(userId, ct);
        if (cart is null) return false;

        var line = cart.Lines.FirstOrDefault(l => l.Id == lineId);
        if (line is null) return false;

        cart.Lines.Remove(line);
        cart.UpdatedAt = DateTime.UtcNow;
        await repo.UpdateAsync(cart, ct);
        return true;
    }

    public async Task<bool> ClearCartAsync(string userId, CancellationToken ct = default)
    {
        var cart = await repo.GetByUserIdAsync(userId, ct);
        if (cart is null) return false;

        cart.Lines.Clear();
        cart.UpdatedAt = DateTime.UtcNow;
        await repo.UpdateAsync(cart, ct);
        return true;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────
    private static CartResponse MapCart(Cart cart)
    {
        var lines = cart.Lines
            .Select(l => new CartLineResponse(
                l.Id, l.ProductId, l.ProductName, l.CatalogNumber,
                l.UnitPrice, l.Quantity, l.UnitPrice * l.Quantity))
            .ToList();

        return new CartResponse(
            cart.Id,
            cart.UserId,
            lines,
            lines.Sum(l => l.LineTotal),
            lines.Sum(l => l.Quantity),
            cart.UpdatedAt);
    }
}
