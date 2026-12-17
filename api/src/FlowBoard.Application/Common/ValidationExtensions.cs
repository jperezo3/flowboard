using FluentValidation;

namespace FlowBoard.Application.Common;

internal static class ValidationExtensions
{
    public static async Task<Error?> ValidateToErrorAsync<T>(this IValidator<T> validator, T instance, CancellationToken ct)
    {
        var result = await validator.ValidateAsync(instance, ct);
        if (result.IsValid)
        {
            return null;
        }

        var details = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        return new Error(ErrorType.Validation, "validation", "Los datos enviados no son válidos.", details);
    }
}
