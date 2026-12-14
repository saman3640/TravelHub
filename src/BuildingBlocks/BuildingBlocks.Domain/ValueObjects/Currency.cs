using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;

namespace BuildingBlocks.Domain.ValueObjects;

/// <summary>
/// ISO 4217 currency code. Two currencies are equal when their codes are equal,
/// so "usd" and "USD" are the same currency.
/// </summary>
public sealed class Currency : ValueObject
{
    private static readonly Currency Irr = new("IRR");
    private static readonly Currency Usd = new("USD");
    private static readonly Currency Eur = new("EUR");

    // Required by EF Core materialization.
    private Currency() => Code = string.Empty;

    private Currency(string code) => Code = code;

    public string Code { get; private set; }

    public static Currency IRR => Irr;

    public static Currency USD => Usd;

    public static Currency EUR => Eur;

    /// <summary>Normalizes the code to upper case. An unknown but well-formed code is accepted.</summary>
    public static Currency From(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant();

        if (normalized is null || normalized.Length != 3 || !normalized.All(char.IsAsciiLetterUpper))
        {
            throw DomainException.Create(
                "currency.invalid_code",
                $"'{code}' is not a valid ISO 4217 currency code.");
        }

        return normalized switch
        {
            "IRR" => Irr,
            "USD" => Usd,
            "EUR" => Eur,
            _ => new Currency(normalized),
        };
    }

    public override string ToString() => Code;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Code;
    }
}
