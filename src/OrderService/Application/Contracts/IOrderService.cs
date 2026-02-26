using OrderService.Domain.Enums;
using OrderService.Models.Requests;
using OrderService.Models.Responses;

namespace OrderService.Application.Contracts;

public interface IOrderService
{
    Task<PagedOrderResponse> GetMyOrdersAsync(string userId, int page, int pageSize, CancellationToken ct = default);
    Task<OrderResponse?> GetMyOrderByIdAsync(string userId, int id, CancellationToken ct = default);
    Task<OrderResponse> CreateOrderAsync(string userId, string userEmail, CreateOrderRequest request, CancellationToken ct = default);
    Task<bool> CancelMyOrderAsync(string userId, int id, CancellationToken ct = default);

    // Admin
    Task<PagedOrderResponse> GetAllOrdersAsync(int page, int pageSize, OrderStatus? statusFilter, CancellationToken ct = default);
    Task<OrderResponse?> GetOrderByIdAdminAsync(int id, CancellationToken ct = default);
    Task<OrderResponse?> UpdateOrderStatusAsync(int id, UpdateOrderStatusRequest request, CancellationToken ct = default);
    Task<bool> DeleteOrderAsync(int id, CancellationToken ct = default);
}
