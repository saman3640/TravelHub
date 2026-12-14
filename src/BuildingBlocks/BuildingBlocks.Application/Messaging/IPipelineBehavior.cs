namespace BuildingBlocks.Application.Messaging;

/// <summary>
/// Code that runs around every handler: validation, logging, transaction.
/// A behavior calls <paramref name="next"/> to continue the pipeline.
/// </summary>
public interface IPipelineBehavior<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(
        TRequest request,
        Func<Task<TResponse>> nextHandler,
        CancellationToken cancellationToken);
}
