using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.ValueObjects;
using BuildingBlocks.Testing;
using TravelHub.Wallet.Domain.Aggregates;
using TravelHub.Wallet.Domain.Entities;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Events;
using TravelHub.Wallet.Domain.Ids;

namespace Wallet.UnitTests;

public class WalletTests
{
    private static readonly TimeProvider Clock = new TestTimeProvider();

    private static TravelHub.Wallet.Domain.Aggregates.Wallet NewWallet() => TravelHub.Wallet.Domain.Aggregates.Wallet.Create(
        Guid.NewGuid(),
        WalletOwnerType.Tenant,
        Currency.IRR,
        Clock);

    private static Money Irr(decimal amount) => Money.Of(amount, Currency.IRR);

    [Fact]
    public void A_new_wallet_is_empty_and_raises_created()
    {
        var wallet = NewWallet();

        Assert.True(wallet.Available.IsZero);
        Assert.True(wallet.Held.IsZero);
        Assert.IsType<WalletCreated>(Assert.Single(wallet.DomainEvents));
    }

    [Fact]
    public void A_deposit_increases_available_and_writes_a_balanced_pair()
    {
        var wallet = NewWallet();

        wallet.Deposit(Irr(1_000_000m), "deposit:1", Clock);

        Assert.Equal(Irr(1_000_000m), wallet.Available);
        Assert.Equal(2, wallet.Entries.Count);
        AssertBalanced(wallet);

        var deposited = Assert.IsType<FundsDeposited>(wallet.DomainEvents.Last());
        Assert.Equal(Irr(1_000_000m), deposited.Amount);
    }

    [Fact]
    public void A_deposit_in_another_currency_is_rejected()
    {
        var wallet = NewWallet();

        var error = Assert.Throws<DomainException>(
            () => wallet.Deposit(Money.Of(10m, Currency.USD), "deposit:1", Clock));

        Assert.Equal("wallet.currency_mismatch", error.Code);
        Assert.Empty(wallet.Entries);
    }

    [Fact]
    public void A_transfer_larger_than_the_available_balance_is_rejected()
    {
        var wallet = NewWallet();
        wallet.Deposit(Irr(100m), "deposit:1", Clock);

        var error = Assert.Throws<DomainException>(
            () => wallet.TransferTo(WalletId.New(), Irr(150m), "transfer:1", Clock));

        Assert.Equal("wallet.insufficient_funds", error.Code);
        Assert.Equal(Irr(100m), wallet.Available);
    }

    [Fact]
    public void A_transfer_moves_money_out_and_raises_funds_transferred()
    {
        var wallet = NewWallet();
        wallet.Deposit(Irr(500m), "deposit:1", Clock);
        wallet.ClearDomainEvents();
        var destination = WalletId.New();

        wallet.TransferTo(destination, Irr(200m), "transfer:1", Clock);

        Assert.Equal(Irr(300m), wallet.Available);
        Assert.True(wallet.Held.IsZero);
        Assert.Equal(Irr(300m), wallet.Total); // 200 left the wallet
        AssertBalanced(wallet);

        var transferred = Assert.IsType<FundsTransferred>(Assert.Single(wallet.DomainEvents));
        Assert.Equal(destination, transferred.DestinationWalletId);
    }

    [Fact]
    public void A_hold_moves_money_from_available_to_held()
    {
        var wallet = NewWallet();
        wallet.Deposit(Irr(500m), "deposit:1", Clock);

        wallet.Hold(Irr(200m), "reservation:1", Clock);

        Assert.Equal(Irr(300m), wallet.Available);
        Assert.Equal(Irr(200m), wallet.Held);
        AssertBalanced(wallet);
    }

    [Fact]
    public void A_hold_larger_than_available_is_rejected()
    {
        var wallet = NewWallet();
        wallet.Deposit(Irr(100m), "deposit:1", Clock);

        var error = Assert.Throws<DomainException>(
            () => wallet.Hold(Irr(101m), "reservation:1", Clock));

        Assert.Equal("wallet.insufficient_funds", error.Code);
    }

    [Fact]
    public void Releasing_more_than_the_held_amount_is_rejected()
    {
        var wallet = NewWallet();
        wallet.Deposit(Irr(500m), "deposit:1", Clock);
        wallet.Hold(Irr(100m), "reservation:1", Clock);

        var error = Assert.Throws<DomainException>(
            () => wallet.ReleaseHold(Irr(150m), "reservation:1", Clock));

        Assert.Equal("wallet.hold_exceeded", error.Code);
    }

    [Fact]
    public void An_operation_without_a_business_reference_is_rejected()
    {
        var wallet = NewWallet();

        var error = Assert.Throws<DomainException>(
            () => wallet.Deposit(Irr(10m), " ", Clock));

        Assert.Equal("wallet.reference_required", error.Code);
        Assert.Empty(wallet.Entries);
    }

    [Fact]
    public void A_ledger_entry_cannot_be_changed_after_it_is_written()
    {
        // Append-only by contract: no public setter on a single ledger property.
        var writableProperties = typeof(LedgerEntry)
            .GetProperties()
            .Where(property => property.SetMethod is { IsPublic: true })
            .Select(property => property.Name);

        Assert.Empty(writableProperties);
    }

    private static void AssertBalanced(TravelHub.Wallet.Domain.Aggregates.Wallet wallet)
    {
        foreach (var group in wallet.Entries.GroupBy(entry => entry.Reference))
        {
            var debits = group.Where(entry => entry.IsDebit).Sum(entry => entry.Amount.Amount);
            var credits = group.Where(entry => entry.IsCredit).Sum(entry => entry.Amount.Amount);

            Assert.Equal(debits, credits);
        }
    }
}
