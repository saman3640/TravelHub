using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Wallet.Api;

/// <summary>
/// Two requests changed the same wallet at the same time. The xmin check rejected the
/// second write; the client must read the new balance and decide again. Never retry
/// a money operation automatically.
/// </summary>
public sealed class ConcurrencyExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<ConcurrencyExceptionHandler> logger) : IExceptionHandler
{
    private static readonly Action<ILogger, Exception?> ConcurrentWriteRejected =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(2, nameof(ConcurrentWriteRejected)),
            "Concurrent modification of a wallet was rejected");

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException)
        {
            return false;
        }

        ConcurrentWriteRejected(logger, null);

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Concurrent modification",
            Detail = "The wallet changed while this request was running. Read it again and repeat the operation.",
            Instance = httpContext.Request.Path,
        };
        problem.Extensions["code"] = "wallet.concurrency_conflict";
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem,
        });
    }
}
