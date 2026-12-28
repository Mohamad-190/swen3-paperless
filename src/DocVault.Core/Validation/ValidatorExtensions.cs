using DocVault.Core.Exceptions;
using FluentValidation;

namespace DocVault.Core.Validation;

public static class ValidatorExtensions
{
    // Wirft die passende Exception der Business-Schicht mit allen Meldungen des Validators.
    public static void EnsureValid<T>(this IValidator<T> validator, T entity, Func<string, BusinessValidationException> createException)
    {
        var result = validator.Validate(entity);
        if (!result.IsValid)
            throw createException(string.Join(" ", result.Errors.Select(e => e.ErrorMessage)));
    }
}
