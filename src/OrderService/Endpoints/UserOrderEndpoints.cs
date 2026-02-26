using FastEndpoints;
using OrderService.Application.Contracts;
using OrderService.Domain.Enums;
using OrderService.Models.Requests;
using System.Security.Claims;

namespace OrderService.Endpoints;

// ORD-001: GET /api/orders — get my orders (paginated)
public class GetMyOrdersEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/orders");
        Description(d => d.WithTags("Orders"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        int page     = Query<int>("page", isRequired: false) is > 0 and var p ? p : 1;
        int pageSize = Query<int>("pageSize", isRequired: false) is > 0 and var ps ? ps : 10;

        var result = await orderService.GetMyOrdersAsync(userId, page, pageSize, ct);
        await SendOkAsync(result, ct);
    }
}

// ORD-002: GET /api/orders/{id} — get my order by id
public class GetMyOrderByIdEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/api/orders/{id}");
        Description(d => d.WithTags("Orders"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var id    = Route<int>("id");
        var order = await orderService.GetMyOrderByIdAsync(userId, id, ct);
        if (order is null) await SendNotFoundAsync(ct);
        else await SendOkAsync(order, ct);
    }
}

// ORD-003: POST /api/orders — place a new order
public class CreateOrderEndpoint(IOrderService orderService) : Endpoint<CreateOrderRequest>
{
    public override void Configure()
    {
        Post("/api/orders");
        Description(d => d.WithTags("Orders"));
    }

    public override async Task HandleAsync(CreateOrderRequest req, CancellationToken ct)
    {
        var userId    = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var order = await orderService.CreateOrderAsync(userId, userEmail, req, ct);
        await SendCreatedAtAsync<GetMyOrderByIdEndpoint>(new { id = order.Id }, order, cancellation: ct);
    }
}

// ORD-004: PUT /api/orders/{id}/cancel — cancel a pending order
public class CancelMyOrderEndpoint(IOrderService orderService) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Put("/api/orders/{id}/cancel");
        Description(d => d.WithTags("Orders"));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = User.FindFirst("sub")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId)) { await SendUnauthorizedAsync(ct); return; }

        var id      = Route<int>("id");
        var success = await orderService.CancelMyOrderAsync(userId, id, ct);
        if (success) await SendNoContentAsync(ct);
        else await SendErrorsAsync(409, ct);
    }
}
