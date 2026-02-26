namespace CatalogService.Models.Requests.Products;

public class UpdateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string CatalogNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int NumberInStock { get; set; }
    public bool ShowAsSpecialOffer { get; set; }
    public bool ShowAtMainPage { get; set; }
    public int CategoryId { get; set; }
    public int? SubcategoryId { get; set; }
    /// <summary>Base64-encoded image data. Null = keep existing image.</summary>
    public string? ImageBase64 { get; set; }
    public string? ImageMimeType { get; set; }
}
