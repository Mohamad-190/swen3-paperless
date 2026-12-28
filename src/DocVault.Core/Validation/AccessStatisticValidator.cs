using DocVault.Core.BusinessEntities;
using FluentValidation;

namespace DocVault.Core.Validation;

public class AccessStatisticValidator : AbstractValidator<AccessStatistic>
{
    public AccessStatisticValidator()
    {
        RuleFor(a => a.DocumentId).NotEmpty();
        RuleFor(a => a.Source).NotEmpty().MaximumLength(100);
        RuleFor(a => a.AccessCount).GreaterThanOrEqualTo(0);
    }
}
