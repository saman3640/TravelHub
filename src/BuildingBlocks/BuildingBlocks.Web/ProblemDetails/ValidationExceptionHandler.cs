using BuildingBlocks.Application.Validation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Web.Errors;

/// <summary>
/// A request that fails its validator becomes a 400 with the field list, in the same
/// shape for every service. The handler never sees the data, only the messages.
/// </summary>
public sealed class ValidationExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ValidationException validationException)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        await TypedResults.ValidationProblem(
                validationException.Errors,
                title: "One or more validation errors occurred.",
                extensions: new Dictionary<string, object?> { ["code"] = "validation.failed" })
            .ExecuteAsync(httpContext);

        return true;
    }
}
