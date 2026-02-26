using Microsoft.EntityFrameworkCore;
using OrderService.Application.Contracts;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Data;

namespace OrderService.Infrastructure.Repositories;

public class OrderRepository(OrderDbContext db) : IOrderRepository
{
    private IQueryable<Order> WithLines =>
        db.Orders.Include(o => o.Lines).AsNoTracking();

    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedByUserAsync(
        string userId, int page, int pageSize, CancellationToken ct = default)
    {
        var query = WithLines.Where(o => o.UserId == userId)
                             .OrderByDescending(o => o.CreatedAt);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedAllAsync(
        int page, int pageSize, OrderStatus? statusFilter, CancellationToken ct = default)
    {
        var query = WithLines.OrderByDescending(o => o.CreatedAt);
        if (statusFilter.HasValue)
            query = (IOrderedQueryable<Order>)query.Where(o => o.Status == statusFilter.Value);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<Order?> GetByIdAsync(int id, CancellationToken ct = default) =>
        WithLines.AsSplitQuery().FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<Order?> GetByIdAndUserAsync(int id, string userId, CancellationToken ct = default) =>
        WithLines.FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId, ct);

    public async Task<Order> CreateAsync(Order order, CancellationToken ct = default)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return order;
    }

    public async Task UpdateAsync(Order order, CancellationToken ct = default)
    {
        db.Orders.Update(order);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Order order, CancellationToken ct = default)
    {
        db.Orders.Remove(order);
        await db.SaveChangesAsync(ct);
    }
}
