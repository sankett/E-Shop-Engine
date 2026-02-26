namespace SettingsService.Domain.Entities;

public class AppSettings
{
    public int Id { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public string? StoreDescription { get; set; }
    public string? StoreEmail { get; set; }
    public string? StorePhone { get; set; }
    public string? LogoUrl { get; set; }
    public byte[]? LogoData { get; set; }
    public string? LogoMimeType { get; set; }
    public string? Street { get; set; }
    public string? City { get; set; }
    public string? Zip { get; set; }
    public string? Country { get; set; }
    public decimal? DefaultTaxRate { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByUserId { get; set; }
}
