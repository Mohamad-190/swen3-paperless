using DocVault.Core.BusinessEntities;
using FluentValidation;

namespace DocVault.Core.Validation;

public class TagValidator : AbstractValidator<Tag>
{
    public TagValidator()
    {
        RuleFor(t => t.Name)
            .NotEmpty().WithMessage("Name must not be empty.")
            .MaximumLength(50).WithMessage("Name must not exceed 50 characters.");
        RuleFor(t => t.Color)
            .MaximumLength(20).WithMessage("Color must not exceed 20 characters.");
    }
}
