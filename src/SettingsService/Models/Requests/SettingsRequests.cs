namespace SettingsService.Models.Requests;

public record UpdateSettingsRequest(
    string StoreName,
    string? StoreDescription,
    string? StoreEmail,
    string? StorePhone,
    string? Street,
    string? City,
    string? Zip,
    string? Country,
    decimal? DefaultTaxRate);
