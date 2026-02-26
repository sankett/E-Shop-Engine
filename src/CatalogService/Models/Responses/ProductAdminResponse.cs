namespace CatalogService.Models.Responses;

/// <summary>Full product response for admin — includes raw image metadata.</summary>
public class ProductAdminResponse
{
    public int Id { get; set; }
    public string CatalogNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int NumberInStock { get; set; }
    public bool ShowAsSpecialOffer { get; set; }
    public bool ShowAtMainPage { get; set; }
    public bool HasImage { get; set; }
    public string? ImageMimeType { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Edited { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int? SubcategoryId { get; set; }
    public string? SubcategoryName { get; set; }
}
