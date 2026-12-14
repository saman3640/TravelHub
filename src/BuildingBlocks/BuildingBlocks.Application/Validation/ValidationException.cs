namespace BuildingBlocks.Application.Validation;

/// <summary>
/// One or more input rules failed. It is not a domain rule: the request shape was wrong,
/// so the API answers 400 and lists the fields.
/// </summary>
public sealed class ValidationException : Exception
{
    public ValidationException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.") =>
        Errors = errors;

    public IDictionary<string, string[]> Errors { get; }
}
