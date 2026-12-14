using BuildingBlocks.Application.Messaging;
using FluentValidation;

namespace BuildingBlocks.Application.Validation;

/// <summary>
/// Runs every validator registered for the request before the handler starts.
/// The handler can then trust the shape of its input and only enforce business rules.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    public async Task<TResponse> HandleAsync(
        TRequest request,
        Func<Task<TResponse>> nextHandler,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await nextHandler();
        }

        var context = new ValidationContext<TRequest>(request);

        var results = await Task.WhenAll(
            validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        var failures = results
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count == 0)
        {
            return await nextHandler();
        }

        var errors = failures
            .GroupBy(failure => failure.PropertyName, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).ToArray(),
                StringComparer.Ordinal);

        throw new ValidationException(errors);
    }
}
