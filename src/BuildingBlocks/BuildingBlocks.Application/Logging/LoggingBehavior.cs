using System.Diagnostics;
using BuildingBlocks.Application.Messaging;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Application.Logging;

/// <summary>
/// Logs one line per request with its duration. The request name and a short id are
/// enough: bodies can hold personal or financial data and must not be logged.
/// </summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly Action<ILogger, string, double, Exception?> RequestHandled =
        LoggerMessage.Define<string, double>(
            LogLevel.Information,
            new EventId(1, nameof(RequestHandled)),
            "Handled {RequestName} in {ElapsedMilliseconds} ms");

    public async Task<TResponse> HandleAsync(
        TRequest request,
        Func<Task<TResponse>> nextHandler,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            return await nextHandler();
        }
        finally
        {
            RequestHandled(logger, requestName, stopwatch.Elapsed.TotalMilliseconds, null);
        }
    }
}
