namespace CatalogService.Models.Requests.Products;

public class GetProductsRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
    public string? SortOrder { get; set; }
    public string? SearchTerm { get; set; }
}
