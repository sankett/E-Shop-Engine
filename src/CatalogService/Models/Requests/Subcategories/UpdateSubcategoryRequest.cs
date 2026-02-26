namespace CatalogService.Models.Requests.Subcategories;

public class UpdateSubcategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
}
