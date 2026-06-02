using FluentValidation;
using FluentValidation.Results;
using MahamayaTraderERP.Domain.Common;
using MediatR;

namespace MahamayaTraderERP.Application.Common.Behaviors;

/// <summary>
/// MediatR pipeline behavior that runs all FluentValidation validators registered
/// for a request before the handler executes. On failure it short-circuits with a
/// failed <see cref="Result"/> / <see cref="Result{T}"/> (matching the app's error
/// convention); for non-<c>Result</c> responses it throws <see cref="ValidationException"/>.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);
        ValidationResult[] results = await Task.WhenAll(
            _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        string[] errors = results
            .SelectMany(r => r.Errors)
            .Where(failure => failure is not null)
            .Select(failure => failure.ErrorMessage)
            .Distinct()
            .ToArray();

        if (errors.Length == 0)
        {
            return await next(cancellationToken);
        }

        if (TryCreateFailureResult(errors, out TResponse response))
        {
            return response;
        }

        throw new ValidationException(results.SelectMany(r => r.Errors));
    }

    private static bool TryCreateFailureResult(string[] errors, out TResponse response)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            response = (TResponse)(object)Result.Failure(errors);
            return true;
        }

        if (typeof(TResponse).IsGenericType &&
            typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            Type valueType = typeof(TResponse).GetGenericArguments()[0];
            Type closedResult = typeof(Result<>).MakeGenericType(valueType);
            var failureMethod = closedResult.GetMethod(
                nameof(Result.Failure), new[] { typeof(IEnumerable<string>) })!;

            response = (TResponse)failureMethod.Invoke(null, new object[] { errors })!;
            return true;
        }

        response = default!;
        return false;
    }
}
