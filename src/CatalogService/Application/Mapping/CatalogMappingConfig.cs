using CatalogService.Domain.Entities;
using CatalogService.Models.Responses;
using Mapster;

namespace CatalogService.Application.Mapping;

public static class CatalogMappingConfig
{
    public static void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Product, ProductResponse>()
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty)
            .Map(dest => dest.SubcategoryName, src => src.Subcategory != null ? src.Subcategory.Name : null)
            .Map(dest => dest.ImageUrl, src => $"/api/catalog/products/{src.Id}/image");

        config.NewConfig<Product, ProductAdminResponse>()
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty)
            .Map(dest => dest.SubcategoryName, src => src.Subcategory != null ? src.Subcategory.Name : null)
            .Map(dest => dest.HasImage, src => src.ImageData != null && src.ImageData.Length > 0);

        config.NewConfig<Category, CategoryResponse>()
            .Map(dest => dest.Subcategories, src => src.Subcategories.Adapt<List<SubcategoryResponse>>(config));

        config.NewConfig<Category, CategoryAdminResponse>()
            .Map(dest => dest.ProductCount, src => src.Products != null ? src.Products.Count : 0)
            .Map(dest => dest.Subcategories, src => src.Subcategories.Adapt<List<SubcategoryAdminResponse>>(config));

        config.NewConfig<Subcategory, SubcategoryResponse>();

        config.NewConfig<Subcategory, SubcategoryAdminResponse>()
            .Map(dest => dest.CategoryName, src => src.Category != null ? src.Category.Name : string.Empty)
            .Map(dest => dest.ProductCount, src => src.Products != null ? src.Products.Count : 0);
    }
}
