namespace CartService.Models.Requests;

public record AddCartItemRequest(
    int ProductId,
    string ProductName,
    string? CatalogNumber,
    decimal UnitPrice,
    int Quantity);

public record UpdateCartItemRequest(int Quantity);
