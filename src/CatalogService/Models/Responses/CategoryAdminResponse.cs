namespace CatalogService.Models.Responses;

public class CategoryAdminResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int ProductCount { get; set; }
    public IReadOnlyList<SubcategoryAdminResponse> Subcategories { get; set; } = Array.Empty<SubcategoryAdminResponse>();
}
