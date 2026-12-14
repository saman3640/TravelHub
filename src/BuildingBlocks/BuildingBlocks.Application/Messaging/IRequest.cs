namespace BuildingBlocks.Application.Messaging;

/// <summary>
/// One request with one response. A command changes state; a query returns data.
/// The API layer only knows this interface, so it cannot call a domain method directly.
/// </summary>
public interface IRequest<out TResponse>
{
}

/// <summary>Writes something and returns the new state.</summary>
public interface ICommand<out TResponse> : IRequest<TResponse>
{
}

/// <summary>Reads data and changes nothing.</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>
{
}
