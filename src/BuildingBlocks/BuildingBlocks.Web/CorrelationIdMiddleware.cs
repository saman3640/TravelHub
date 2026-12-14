using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;

namespace BuildingBlocks.Web;

/// <summary>
/// Gives every request one id and returns it in the response header. Logs of all
/// layers use the same id, so one request can be followed across services.
/// The client may send its own id in <c>X-Correlation-Id</c>; we accept it only if it is short and safe.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";
    public const string ItemKey = "CorrelationId";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers[HeaderName]);

        context.Items[ItemKey] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Response.Headers[HeaderName] = correlationId;

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }

    /// <summary>Never log or return untrusted free text: keep it short and alphanumeric.</summary>
    private static string ResolveCorrelationId(StringValues incoming)
    {
        var candidate = incoming.ToString();

        if (candidate.Length is > 0 and <= 64 && candidate.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
        {
            return candidate;
        }

        return Guid.NewGuid().ToString("N");
    }
}
