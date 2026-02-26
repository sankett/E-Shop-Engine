namespace IdentityService.Models.Responses;

public record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public record UserProfileResponse(
    string Id,
    string Email,
    string FirstName,
    string LastName,
    string? Street,
    string? City,
    string? Zip,
    string? PhoneNumber,
    IReadOnlyList<string> Roles);

public record UserAdminResponse(
    string Id,
    string Email,
    string FirstName,
    string LastName,
    bool EmailConfirmed,
    bool LockoutEnabled,
    DateTime CreatedAt,
    IReadOnlyList<string> Roles);

public record PagedUsersResponse(
    IReadOnlyList<UserAdminResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);
