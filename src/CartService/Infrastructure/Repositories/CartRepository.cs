using CartService.Application.Contracts;
using CartService.Domain.Entities;
using CartService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CartService.Infrastructure.Repositories;

public class CartRepository(CartDbContext db) : ICartRepository
{
    public Task<Cart?> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
        db.Carts
          .Include(c => c.Lines)
          .FirstOrDefaultAsync(c => c.UserId == userId, ct);

    public async Task<Cart> CreateAsync(Cart cart, CancellationToken ct = default)
    {
        db.Carts.Add(cart);
        await db.SaveChangesAsync(ct);
        return cart;
    }

    public async Task UpdateAsync(Cart cart, CancellationToken ct = default)
    {
        db.Carts.Update(cart);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteByUserIdAsync(string userId, CancellationToken ct = default)
    {
        var cart = await db.Carts.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart is not null)
        {
            db.Carts.Remove(cart);
            await db.SaveChangesAsync(ct);
        }
    }
}
