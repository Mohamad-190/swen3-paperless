using DocVault.Core.BusinessEntities;
using FluentValidation;

namespace DocVault.Core.Validation;

public class FolderValidator : AbstractValidator<Folder>
{
    public FolderValidator()
    {
        RuleFor(f => f.Name)
            .NotEmpty().WithMessage("Name must not be empty.")
            .MaximumLength(100).WithMessage("Name must not exceed 100 characters.");
        RuleFor(f => f.Description)
            .MaximumLength(500).WithMessage("Description must not exceed 500 characters.");
    }
}
