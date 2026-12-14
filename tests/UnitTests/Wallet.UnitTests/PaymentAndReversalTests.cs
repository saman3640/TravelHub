using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Aggregates;
using TravelHub.Wallet.Domain.Enums;

namespace Wallet.UnitTests;

public sealed class ReversalTests
{
    [Fact]
    public void Given_a_deposit_When_it_is_reversed_Then_the_ledger_holds_both_stories()
    {
        var wallet = Funded(100m, "deposit:1");

        wallet.ReverseDeposit("deposit:1", TimeProvider.System);

        Assert.Equal(0m, wallet.Available.Amount);
        Assert.Equal(4, wallet.Entries.Count);
        Assert.Contains(wallet.Entries, entry => entry.Reference == "reversal:deposit:1");
    }

    [Fact]
    public void Given_a_spent_deposit_When_it_is_reversed_Then_the_reversal_is_refused()
    {
        var wallet = Funded(50m, "deposit:2");
        wallet.Withdraw(Money.Of(40m, Currency.USD), "payout:1", TimeProvider.System);

        var exception = Assert.Throws<DomainException>(
            () => wallet.ReverseDeposit("deposit:2", TimeProvider.System));

        Assert.Equal("wallet.insufficient_funds", exception.Code);
    }

    [Fact]
    public void Given_a_reversed_deposit_When_it_is_reversed_again_Then_it_is_refused()
    {
        var wallet = Funded(20m, "deposit:3");
        wallet.ReverseDeposit("deposit:3", TimeProvider.System);

        var exception = Assert.Throws<DomainException>(
            () => wallet.ReverseDeposit("deposit:3", TimeProvider.System));

        Assert.Equal("wallet.already_reversed", exception.Code);
    }

    [Fact]
    public void Given_a_transfer_When_both_sides_run_Then_the_total_is_unchanged()
    {
        var source = Funded(100m, "deposit:4");
        var destination = MoneyWallet();

        var amount = Money.Of(30m, Currency.USD);
        source.TransferTo(destination.Id, amount, "transfer:1", TimeProvider.System);
        destination.ReceiveTransfer(amount, "transfer:1", TimeProvider.System);

        Assert.Equal(70m, source.Available.Amount);
        Assert.Equal(30m, destination.Available.Amount);
        Assert.Equal(100m, source.Total.Amount + destination.Total.Amount);
    }

    [Fact]
    public void Given_a_ledger_When_it_is_checked_Then_every_reference_balances()
    {
        var wallet = Funded(100m, "deposit:5");
        wallet.Withdraw(Money.Of(25m, Currency.USD), "payout:2", TimeProvider.System);
        wallet.Deposit(Money.Of(50m, Currency.USD), "deposit:6", TimeProvider.System);
        wallet.ReverseDeposit("deposit:6", TimeProvider.System);

        foreach (var reference in wallet.Entries.Select(entry => entry.Reference).Distinct())
        {
            var entries = wallet.Entries.Where(entry => entry.Reference == reference).ToList();
            var debit = entries.Where(entry => entry.IsDebit).Sum(entry => entry.Amount.Amount);
            var credit = entries.Where(entry => entry.IsCredit).Sum(entry => entry.Amount.Amount);

            Assert.Equal(debit, credit);
        }
    }

    private static TravelHub.Wallet.Domain.Aggregates.Wallet Funded(decimal amount, string reference)
    {
        var wallet = MoneyWallet();
        wallet.Deposit(Money.Of(amount, Currency.USD), reference, TimeProvider.System);

        return wallet;
    }

    private static TravelHub.Wallet.Domain.Aggregates.Wallet MoneyWallet() =>
        TravelHub.Wallet.Domain.Aggregates.Wallet.Create(
            Guid.NewGuid(),
            WalletOwnerType.Tenant,
            Currency.USD,
            TimeProvider.System);
}

public sealed class PaymentTests
{
    [Fact]
    public void Given_a_pending_payment_When_the_provider_accepts_Then_it_is_succeeded_once()
    {
        var payment = Start(120m);

        payment.RecordAttempt(true, null, "SIM-1", TimeProvider.System);

        Assert.Equal(PaymentStatus.Succeeded, payment.Status);
        Assert.Equal("SIM-1", payment.ProviderReference);
        Assert.Single(payment.Attempts);

        // A late callback cannot change a final payment.
        Assert.Throws<DomainException>(
            () => payment.RecordAttempt(false, "late", null, TimeProvider.System));
    }

    [Fact]
    public void Given_a_declined_payment_When_it_is_recorded_Then_the_reason_is_kept()
    {
        var payment = Start(10m);

        payment.RecordAttempt(false, "Declined by the simulator", null, TimeProvider.System);

        Assert.Equal(PaymentStatus.Failed, payment.Status);
        Assert.Equal("Declined by the simulator", payment.FailureReason);
        Assert.False(payment.Attempts.Single().Succeeded);
    }

    [Fact]
    public void Given_a_succeeded_attempt_without_reference_When_it_is_recorded_Then_it_is_refused()
    {
        var payment = Start(10m);

        var exception = Assert.Throws<DomainException>(
            () => payment.RecordAttempt(true, null, null, TimeProvider.System));

        Assert.Equal("payment.provider_reference_required", exception.Code);
    }

    [Fact]
    public void Given_a_zero_amount_When_a_payment_starts_Then_it_is_refused()
    {
        Assert.Throws<DomainException>(() => Start(0m));
    }

    private static Payment Start(decimal amount) => Payment.Start(
        Guid.NewGuid(),
        Money.Of(amount, Currency.USD),
        PaymentProviderKind.Simulated,
        TimeProvider.System);
}
