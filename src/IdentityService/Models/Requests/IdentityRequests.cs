namespace IdentityService.Models.Requests;

public record RegisterRequest(string Email, string Password, string FirstName, string LastName);

public record LoginRequest(string Email, string Password);

public record RefreshTokenRequest(string RefreshToken);

public record UpdateProfileRequest(
    string FirstName,
    string LastName,
    string? Street,
    string? City,
    string? Zip,
    string? PhoneNumber);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

public record CreateUserRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles);

public record UpdateUserRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool LockoutEnabled);

public record AssignRoleRequest(string Role);

public record CreateRoleRequest(string Name);
