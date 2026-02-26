using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Products;
using FastEndpoints;
using FluentValidation;

namespace CatalogService.Endpoints.Products;

public class UpdateProductValidator : Validator<UpdateProductRequest>
{
    public UpdateProductValidator(ICategoryRepository categories)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required.")
            .MaximumLength(200).WithMessage("Product name must not exceed 200 characters.");

        RuleFor(x => x.CatalogNumber)
            .NotEmpty().WithMessage("Catalog number is required.")
            .MaximumLength(50).WithMessage("Catalog number must not exceed 50 characters.");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0.");

        RuleFor(x => x.NumberInStock)
            .GreaterThanOrEqualTo(0).WithMessage("Number in stock cannot be negative.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("A valid category is required.")
            .MustAsync(async (id, ct) => await categories.ExistsAsync(id, ct))
            .WithMessage("The specified category does not exist.");

        RuleFor(x => x.ImageMimeType)
            .Must(mime => mime is null || mime.StartsWith("image/"))
            .WithMessage("Image MIME type must be a valid image type (e.g. image/jpeg).");
    }
}
