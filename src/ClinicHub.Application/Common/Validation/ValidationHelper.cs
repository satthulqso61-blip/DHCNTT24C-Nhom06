using ClinicHub.Domain.Common;
using FluentValidation;
using FluentValidation.Results;

namespace ClinicHub.Application.Common.Validation;

internal static class ValidationHelper
{
    public static async Task<Error?> ValidateAsync<T>(
        IValidator<T> validator,
        T instance,
        CancellationToken cancellationToken)
    {
        ValidationResult result = await validator.ValidateAsync(instance, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errorsByField = result.Errors
            .GroupBy(e => ToCamelCase(e.PropertyName))
            .ToDictionary(
                g => g.Key,
                g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

        var extensions = new Dictionary<string, object?>
        {
            ["errors"] = errorsByField
        };

        return new Error(
            "validation.failed",
            "One or more validation errors occurred.",
            ErrorType.Validation,
            extensions);
    }

    private static string ToCamelCase(string propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return "request";
        }

        if (propertyName.Length == 1)
        {
            return propertyName.ToLowerInvariant();
        }

        return char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
    }
}
