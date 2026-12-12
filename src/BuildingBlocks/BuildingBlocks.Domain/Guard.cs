using BuildingBlocks.Domain.Exceptions;

namespace BuildingBlocks.Domain;

/// <summary>
/// Small guard helper so invariants read like sentences and throw DomainException
/// (a business rule) instead of ArgumentException (a programming error).
/// </summary>
public static class Guard
{
    public static T NotNull<T>(T? value, string parameterName)
        where T : class =>
        value ?? throw new DomainException($"'{parameterName}' must not be null.");

    public static string NotNullOrWhiteSpace(string? value, string parameterName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new DomainException($"'{parameterName}' must not be empty.")
            : value;

    public static T Against<T>(Func<T, bool> isInvalid, T value, string code, string message) =>
        isInvalid(value) ? throw DomainException.Create(code, message) : value;
}
