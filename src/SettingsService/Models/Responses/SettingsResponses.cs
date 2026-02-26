namespace SettingsService.Models.Responses;

// Public (limited) view
public record PublicSettingsResponse(
    string StoreName,
    string? StoreDescription,
    string? StoreEmail,
    string? StorePhone,
    bool HasLogo,
    string? Street,
    string? City,
    string? Zip,
    string? Country);

// Full admin view
public record AdminSettingsResponse(
    int Id,
    string StoreName,
    string? StoreDescription,
    string? StoreEmail,
    string? StorePhone,
    bool HasLogo,
    string? LogoUrl,
    string? Street,
    string? City,
    string? Zip,
    string? Country,
    decimal? DefaultTaxRate,
    DateTime UpdatedAt,
    string? UpdatedByUserId);
