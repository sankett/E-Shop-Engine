using CartService.Models.Requests;
using CartService.Models.Responses;

namespace CartService.Application.Contracts;

public interface ICartService
{
    Task<CartResponse?> GetCartAsync(string userId, CancellationToken ct = default);
    Task<CartResponse> AddItemAsync(string userId, AddCartItemRequest request, CancellationToken ct = default);
    Task<CartResponse?> UpdateItemAsync(string userId, int lineId, UpdateCartItemRequest request, CancellationToken ct = default);
    Task<bool> RemoveItemAsync(string userId, int lineId, CancellationToken ct = default);
    Task<bool> ClearCartAsync(string userId, CancellationToken ct = default);
}
