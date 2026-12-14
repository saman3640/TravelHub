using BuildingBlocks.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildingBlocks.Persistence;

/// <summary>
/// One mapping for money, used by every service. If one service stored money with a
/// different precision, totals would not match across the platform.
/// </summary>
public static class MoneyMapping
{
    /// <summary>decimal(19,4): 15 digits before the comma, 4 after. Matches Money.MaxAmount.</summary>
    public const int Precision = 19;
    public const int Scale = 4;

    public static PropertyBuilder<Currency> HasCurrencyConversion(this PropertyBuilder<Currency> property, string columnName) =>
        property
            .HasConversion(currency => currency.Code, code => Currency.From(code))
            .HasColumnName(columnName)
            .HasMaxLength(3)
            .IsRequired();

    public static PropertyBuilder<decimal> HasAmountPrecision(this PropertyBuilder<decimal> property, string columnName) =>
        property
            .HasColumnName(columnName)
            .HasPrecision(Precision, Scale)
            .IsRequired();
}
