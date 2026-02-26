using FastEndpoints;
using OrderService.Application.Contracts;
using OrderService.Domain.Enums;
using OrderService.Models.Requests;

namespace OrderService.Endpoints.Admin;

// ORD-005: GET /api/orders/admin — get all orders (admin)
public class GetAllOrdersAdminEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/orders/admin");
        Roles("Administrators");
        Description(d => d.WithTags("Orders:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        int page         = Query<int>("page", isRequired: false) is > 0 and var p ? p : 1;
        int pageSize     = Query<int>("pageSize", isRequired: false) is > 0 and var ps ? ps : 20;
        var statusFilter = Query<string?>("status", isRequired: false) is string s && Enum.TryParse<OrderStatus>(s, out var parsed)
                           ? parsed : (OrderStatus?)null;

        var result = await orderService.GetAllOrdersAsync(page, pageSize, statusFilter, ct);
        await SendOkAsync(result, ct);
    }
}

// ORD-006: GET /api/orders/admin/{id} — get order by id (admin)
public class GetOrderByIdAdminEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/orders/admin/{id}");
        Roles("Administrators");
        Description(d => d.WithTags("Orders:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id    = Route<int>("id");
        var order = await orderService.GetOrderByIdAdminAsync(id, ct);
        if (order is null) await SendNotFoundAsync(ct);
        else await SendOkAsync(order, ct);
    }
}

// ORD-007: PUT /api/orders/admin/{id}/status — update order status (admin)
public class UpdateOrderStatusEndpoint(IOrderService orderService) : Endpoint<UpdateOrderStatusRequest>
{
    public override void Configure()
    {
        Put("/api/orders/admin/{id}/status");
        Roles("Administrators");
        Description(d => d.WithTags("Orders:Admin"));
    }

    public override async Task HandleAsync(UpdateOrderStatusRequest req, CancellationToken ct)
    {
        var id    = Route<int>("id");
        var order = await orderService.UpdateOrderStatusAsync(id, req, ct);
        if (order is null) await SendNotFoundAsync(ct);
        else await SendOkAsync(order, ct);
    }
}

// ORD-008: DELETE /api/orders/admin/{id} — delete order (admin)
public class DeleteOrderAdminEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/orders/admin/{id}");
        Roles("Administrators");
        Description(d => d.WithTags("Orders:Admin"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var id      = Route<int>("id");
        var deleted = await orderService.DeleteOrderAsync(id, ct);
        if (deleted) await SendNoContentAsync(ct);
        else await SendNotFoundAsync(ct);
    }
}
