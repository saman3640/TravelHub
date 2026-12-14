using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;

namespace BuildingBlocks.Domain.ValueObjects;

/// <summary>
/// An amount with a currency. Always positive or zero: direction is expressed by
/// debit/credit, never by a minus sign. Scale is fixed to 4 decimals (decimal(19,4)).
/// </summary>
public sealed class Money : ValueObject
{
    public const int Scale = 4;

    /// <summary>Largest value that fits in decimal(19,4).</summary>
    public const decimal MaxAmount = 99_999_999_999_999.9999m;

    // Required by EF Core materialization. The factory methods stay the only public path.
    private Money() => Currency = null!;

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public bool IsZero => Amount == 0m;

    public bool IsPositive => Amount > 0m;

    public static Money Zero(Currency currency) => Of(0m, currency);

    public static Money Of(decimal amount, Currency currency)
    {
        if (currency is null)
        {
            throw DomainException.Create("money.currency_required", "An amount must have a currency.");
        }

        if (amount < 0m)
        {
            throw DomainException.Create(
                "money.negative_amount",
                "An amount must not be negative. Use debit/credit for direction.");
        }

        if (amount > MaxAmount)
        {
            throw DomainException.Create(
                "money.amount_too_large",
                $"An amount must not be larger than {MaxAmount}.");
        }

        if (decimal.Round(amount, Scale) != amount)
        {
            throw DomainException.Create(
                "money.invalid_scale",
                $"An amount must have at most {Scale} decimal places.");
        }

        return new Money(amount, currency);
    }

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return Of(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);

        if (other.Amount > Amount)
        {
            throw DomainException.Create(
                "money.negative_result",
                "The result of the subtraction would be negative.");
        }

        return Of(Amount - other.Amount, Currency);
    }

    public bool IsGreaterThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount > other.Amount;
    }

    public bool IsGreaterThanOrEqualTo(Money other)
    {
        EnsureSameCurrency(other);
        return Amount >= other.Amount;
    }

    public override string ToString() => $"{Amount:0.####} {Currency.Code}";

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    private void EnsureSameCurrency(Money other)
    {
        if (other is null)
        {
            throw DomainException.Create("money.other_required", "A second amount is required.");
        }

        if (!Currency.Equals(other.Currency))
        {
            throw DomainException.Create(
                "money.currency_mismatch",
                $"Cannot combine {Currency.Code} with {other.Currency.Code}.");
        }
    }
}
