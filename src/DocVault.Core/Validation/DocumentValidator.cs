using DocVault.Core.BusinessEntities;
using FluentValidation;

namespace DocVault.Core.Validation;

public class DocumentValidator : AbstractValidator<Document>
{
    private const long MaxFileSizeMb = 20;

    private static readonly string[] AllowedContentTypes = ["application/pdf", "image/png", "image/jpeg"];

    public DocumentValidator()
    {
        RuleFor(d => d.Title)
            .NotEmpty().WithMessage("Title must not be empty.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");
        RuleFor(d => d.FileName)
            .NotEmpty().WithMessage("File name must not be empty.")
            .MaximumLength(255).WithMessage("File name must not exceed 255 characters.");
        RuleFor(d => d.FileSize)
            .GreaterThan(0).WithMessage("File must not be empty.")
            .LessThanOrEqualTo(MaxFileSizeMb * 1024 * 1024).WithMessage($"File must not exceed {MaxFileSizeMb} MB.");
        RuleFor(d => d.ContentType)
            .Must(type => AllowedContentTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"File type '{{PropertyValue}}' is not allowed. Allowed types: {string.Join(", ", AllowedContentTypes)}.");
    }
}
