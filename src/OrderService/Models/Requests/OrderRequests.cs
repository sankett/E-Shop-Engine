using OrderService.Domain.Enums;

namespace OrderService.Models.Requests;

public record CreateOrderLineRequest(
    int ProductId,
    string ProductName,
    string? CatalogNumber,
    decimal UnitPrice,
    int Quantity);

public record CreateOrderRequest(
    string ShippingFirstName,
    string ShippingLastName,
    string ShippingStreet,
    string ShippingCity,
    string ShippingZip,
    IReadOnlyList<CreateOrderLineRequest> Lines);

public record UpdateOrderStatusRequest(OrderStatus Status, string? PaymentTransactionId);
