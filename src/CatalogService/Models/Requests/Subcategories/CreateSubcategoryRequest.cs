namespace CatalogService.Models.Requests.Subcategories;

public class CreateSubcategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
}
