using CatalogService.Application.Contracts;
using CatalogService.Models.Requests.Subcategories;
using FastEndpoints;
using FluentValidation;

namespace CatalogService.Endpoints.Subcategories;

public class CreateSubcategoryValidator : Validator<CreateSubcategoryRequest>
{
    public CreateSubcategoryValidator(ICategoryRepository categories)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Subcategory name is required.")
            .MaximumLength(100).WithMessage("Subcategory name must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("A valid category is required.")
            .MustAsync(async (id, ct) => await categories.ExistsAsync(id, ct))
            .WithMessage("The specified category does not exist.");
    }
}
