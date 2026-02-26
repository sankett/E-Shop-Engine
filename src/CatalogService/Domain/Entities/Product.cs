namespace CatalogService.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string CatalogNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int NumberInStock { get; set; }
    public byte[]? ImageData { get; set; }
    public string? ImageMimeType { get; set; }
    public bool ShowAsSpecialOffer { get; set; }
    public bool ShowAtMainPage { get; set; }
    public DateTime Created { get; set; }
    public DateTime? Edited { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int? SubcategoryId { get; set; }
    public Subcategory? Subcategory { get; set; }
}
