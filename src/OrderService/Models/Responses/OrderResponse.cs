using OrderService.Domain.Enums;

namespace OrderService.Models.Responses;

public record OrderLineResponse(
    int Id,
    int ProductId,
    string ProductName,
    string? CatalogNumber,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public record OrderResponse(
    int Id,
    string UserId,
    string UserEmail,
    string ShippingFirstName,
    string ShippingLastName,
    string ShippingStreet,
    string ShippingCity,
    string ShippingZip,
    OrderStatus Status,
    string StatusLabel,
    decimal TotalAmount,
    string? PaymentTransactionId,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<OrderLineResponse> Lines);

public record PagedOrderResponse(
    IReadOnlyList<OrderResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages,
    bool HasNextPage,
    bool HasPreviousPage);
