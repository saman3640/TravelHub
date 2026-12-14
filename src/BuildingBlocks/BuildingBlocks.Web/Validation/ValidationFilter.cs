using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Web.Validation;

/// <summary>
/// Checks DataAnnotations on the request body before the endpoint runs, so the domain
/// only sees well-shaped data. Business rules stay in the domain; this checks shape only.
/// </summary>
public sealed class ValidationFilter<T> : IEndpointFilter
    where T : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var argument = context.Arguments.OfType<T>().FirstOrDefault();

        if (argument is null)
        {
            return TypedResults.Problem(
                title: "A request body is required",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(argument, new ValidationContext(argument), results, validateAllProperties: true);

        if (isValid)
        {
            return await next(context);
        }

        var errors = results
            .SelectMany(result => (result.MemberNames.Any() ? result.MemberNames : ["request"]).Select(member =>
                new { member, message = result.ErrorMessage ?? "The value is not valid." }))
            .GroupBy(error => error.member, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.message).ToArray(),
                StringComparer.Ordinal);

        return TypedResults.ValidationProblem(
            errors,
            title: "One or more validation errors occurred.",
            extensions: new Dictionary<string, object?> { ["code"] = "validation.failed" });
    }
}
