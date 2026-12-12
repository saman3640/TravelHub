namespace BuildingBlocks.Domain.Exceptions;

/// <summary>
/// Raised when a business invariant is broken. Expected and handled by the API
/// exception middleware as a 4xx problem detail, never as an unhandled 500.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Stable machine-readable code, for example "wallet.insufficient_funds".</summary>
    public string? Code { get; init; }

    public static DomainException Create(string code, string message) =>
        new(message) { Code = code };
}
