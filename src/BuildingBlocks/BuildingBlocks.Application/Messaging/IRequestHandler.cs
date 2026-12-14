namespace BuildingBlocks.Application.Messaging;

/// <summary>One handler per request. The handler holds the use case, not the HTTP endpoint.</summary>
public interface IRequestHandler<in TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
