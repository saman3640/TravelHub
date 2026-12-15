using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Entities;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Events;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Aggregates;

/// <summary>
/// A payment to a provider, separate from a wallet. A payment never changes a balance
/// by itself; the deposit that follows a succeeded payment does. Keeping the two apart
/// makes a failed payment a non-event for the ledger.
/// </summary>
public sealed class Payment : AggregateRoot<PaymentId>
{
    private readonly List<PaymentAttempt> _attempts = [];

    private Payment()
    {
    }

    private Payment(PaymentId id, Guid tenantId, Money amount, PaymentProviderKind provider, string? reference)
        : base(id)
    {
        TenantId = tenantId;
        Amount = amount;
        Provider = provider;
        Reference = reference;
        Status = PaymentStatus.Pending;
    }

    public Guid TenantId { get; private set; }

    public Money Amount { get; private set; } = null!;

    public PaymentProviderKind Provider { get; private set; }

    /// <summary>Optional business reference from the caller, for example a reservation code.</summary>
    public string? Reference { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string? ProviderReference { get; private set; }

    public string? FailureReason { get; private set; }

    public IReadOnlyCollection<PaymentAttempt> Attempts => _attempts.AsReadOnly();

    public static Payment Start(
        Guid tenantId,
        Money amount,
        PaymentProviderKind provider,
        TimeProvider clock,
        string? reference = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw DomainException.Create("payment.tenant_required", "A payment needs a tenant.");
        }

        if (amount is null || !amount.IsPositive)
        {
            throw DomainException.Create("payment.amount_not_positive", "The payment amount must be positive.");
        }

        var normalizedReference = reference?.Trim();

        if (normalizedReference is { Length: > 128 })
        {
            throw DomainException.Create("payment.reference_invalid", "The payment reference is too long.");
        }

        return new Payment(
            PaymentId.New(),
            tenantId,
            Money.Of(amount.Amount, amount.Currency),
            provider,
            string.IsNullOrWhiteSpace(normalizedReference) ? null : normalizedReference);
    }

    /// <summary>
    /// Records one provider call. Only a pending payment can move, so a late callback
    /// cannot overwrite a final state.
    /// </summary>
    public void RecordAttempt(
        bool succeeded,
        string? detail,
        string? providerReference,
        TimeProvider clock)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw DomainException.Create(
                "payment.invalid_transition",
                $"A payment in status {Status} cannot record another attempt.");
        }

        var now = clock.GetUtcNow();
        var normalizedReference = providerReference?.Trim();

        if (succeeded && string.IsNullOrWhiteSpace(normalizedReference))
        {
            throw DomainException.Create(
                "payment.provider_reference_required",
                "A succeeded payment needs a provider reference.");
        }

        _attempts.Add(new PaymentAttempt(
            PaymentAttemptId.New(),
            _attempts.Count + 1,
            succeeded,
            detail?.Trim(),
            normalizedReference,
            now));

        if (succeeded)
        {
            Status = PaymentStatus.Succeeded;
            ProviderReference = normalizedReference;
            RaiseDomainEvent(new PaymentSucceeded(Id, TenantId, Amount, normalizedReference!, now));
            return;
        }

        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(detail) ? "The provider declined the payment." : detail.Trim();
        RaiseDomainEvent(new PaymentFailed(Id, TenantId, Amount, FailureReason, now));
    }
}
