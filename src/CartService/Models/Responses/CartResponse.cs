namespace CartService.Models.Responses;

public record CartLineResponse(
    int Id,
    int ProductId,
    string ProductName,
    string? CatalogNumber,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public record CartResponse(
    int Id,
    string UserId,
    IReadOnlyList<CartLineResponse> Lines,
    decimal Total,
    int ItemCount,
    DateTime UpdatedAt);
