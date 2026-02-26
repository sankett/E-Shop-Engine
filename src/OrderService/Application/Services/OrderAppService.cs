using OrderService.Application.Contracts;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Models.Requests;
using OrderService.Models.Responses;

namespace OrderService.Application.Services;

public class OrderAppService(IOrderRepository repo) : IOrderService
{
    // ── User-facing ───────────────────────────────────────────────────────────
    public async Task<PagedOrderResponse> GetMyOrdersAsync(string userId, int page, int pageSize, CancellationToken ct = default)
    {
        var (items, total) = await repo.GetPagedByUserAsync(userId, page, pageSize, ct);
        return BuildPaged(items, total, page, pageSize);
    }

    public async Task<OrderResponse?> GetMyOrderByIdAsync(string userId, int id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAndUserAsync(id, userId, ct);
        return order is null ? null : MapOrder(order);
    }

    public async Task<OrderResponse> CreateOrderAsync(string userId, string userEmail, CreateOrderRequest request, CancellationToken ct = default)
    {
        var order = new Order
        {
            UserId            = userId,
            UserEmail         = userEmail,
            ShippingFirstName = request.ShippingFirstName,
            ShippingLastName  = request.ShippingLastName,
            ShippingStreet    = request.ShippingStreet,
            ShippingCity      = request.ShippingCity,
            ShippingZip       = request.ShippingZip,
            Status            = OrderStatus.Pending,
            CreatedAt         = DateTime.UtcNow,
            UpdatedAt         = DateTime.UtcNow
        };

        foreach (var l in request.Lines)
            order.Lines.Add(new OrderLine
            {
                ProductId    = l.ProductId,
                ProductName  = l.ProductName,
                CatalogNumber = l.CatalogNumber,
                UnitPrice    = l.UnitPrice,
                Quantity     = l.Quantity
            });

        order.TotalAmount = order.Lines.Sum(l => l.UnitPrice * l.Quantity);

        await repo.CreateAsync(order, ct);
        return MapOrder(order);
    }

    public async Task<bool> CancelMyOrderAsync(string userId, int id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAndUserAsync(id, userId, ct);
        if (order is null) return false;
        if (order.Status != OrderStatus.Pending) return false; // can only cancel pending

        order.Status    = OrderStatus.Cancelled;
        order.UpdatedAt = DateTime.UtcNow;
        await repo.UpdateAsync(order, ct);
        return true;
    }

    // ── Admin ─────────────────────────────────────────────────────────────────
    public async Task<PagedOrderResponse> GetAllOrdersAsync(int page, int pageSize, OrderStatus? statusFilter, CancellationToken ct = default)
    {
        var (items, total) = await repo.GetPagedAllAsync(page, pageSize, statusFilter, ct);
        return BuildPaged(items, total, page, pageSize);
    }

    public async Task<OrderResponse?> GetOrderByIdAdminAsync(int id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, ct);
        return order is null ? null : MapOrder(order);
    }

    public async Task<OrderResponse?> UpdateOrderStatusAsync(int id, UpdateOrderStatusRequest request, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, ct);
        if (order is null) return null;

        order.Status                 = request.Status;
        order.PaymentTransactionId   = request.PaymentTransactionId ?? order.PaymentTransactionId;
        order.UpdatedAt              = DateTime.UtcNow;
        await repo.UpdateAsync(order, ct);
        return MapOrder(order);
    }

    public async Task<bool> DeleteOrderAsync(int id, CancellationToken ct = default)
    {
        var order = await repo.GetByIdAsync(id, ct);
        if (order is null) return false;

        await repo.DeleteAsync(order, ct);
        return true;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────
    private static OrderResponse MapOrder(Order o) =>
        new(o.Id, o.UserId, o.UserEmail,
            o.ShippingFirstName, o.ShippingLastName, o.ShippingStreet, o.ShippingCity, o.ShippingZip,
            o.Status, o.Status.ToString(), o.TotalAmount, o.PaymentTransactionId,
            o.CreatedAt, o.UpdatedAt,
            o.Lines.Select(l => new OrderLineResponse(l.Id, l.ProductId, l.ProductName, l.CatalogNumber, l.UnitPrice, l.Quantity, l.UnitPrice * l.Quantity)).ToList());

    private static PagedOrderResponse BuildPaged(IReadOnlyList<Order> items, int total, int page, int pageSize)
    {
        int totalPages = (int)Math.Ceiling(total / (double)pageSize);
        return new(items.Select(MapOrder).ToList(), total, page, pageSize,
                   totalPages, page < totalPages, page > 1);
    }
}
