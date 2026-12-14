using BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Web.Errors;

/// <summary>
/// Turns an expected business rule failure into an RFC 9457 problem detail with a
/// stable <c>code</c>. An unknown exception stays a 500 and is logged without its body.
/// </summary>
public sealed class DomainExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<DomainExceptionHandler> logger) : IExceptionHandler
{
    private static readonly Action<ILogger, string?, int, Exception?> BusinessRuleRejected =
        LoggerMessage.Define<string?, int>(
            LogLevel.Information,
            new EventId(1, nameof(BusinessRuleRejected)),
            "Business rule {Code} rejected the request with status {StatusCode}");

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        var statusCode = MapStatusCode(domainException.Code);

        BusinessRuleRejected(logger, domainException.Code, statusCode, null);

        httpContext.Response.StatusCode = statusCode;

        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = statusCode,
            Title = statusCode == StatusCodes.Status404NotFound ? "Resource not found" : "Request rejected",
            Detail = domainException.Message,
            Instance = httpContext.Request.Path,
            Type = "https://travelhub.local/problems/" + (domainException.Code ?? "domain-rule"),
        };
        problem.Extensions["code"] = domainException.Code ?? "domain.rule_broken";
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = domainException,
            ProblemDetails = problem,
        });
    }

    /// <summary>
    /// One place decides the HTTP status for a domain code. Clients depend on the code,
    /// not on the message, so the message can change without breaking them.
    /// </summary>
    private static int MapStatusCode(string? code) => code switch
    {
        null => StatusCodes.Status400BadRequest,
        _ when code.EndsWith(".not_found", StringComparison.Ordinal) => StatusCodes.Status404NotFound,
        _ when code.EndsWith(".forbidden", StringComparison.Ordinal) => StatusCodes.Status403Forbidden,
        _ when code.EndsWith(".already_inactive", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".email_duplicate", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".already_exists", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".code_duplicate", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".invalid_transition", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".key_conflict", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".in_progress", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".already_reversed", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ when code.EndsWith(".closed", StringComparison.Ordinal) => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest,
    };
}
