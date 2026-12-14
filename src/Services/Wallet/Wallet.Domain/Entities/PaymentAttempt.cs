using BuildingBlocks.Domain.Primitives;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Entities;

/// <summary>
/// One call to the payment provider. It is kept even when it fails, so support can see
/// what happened and when. Attempts are never edited.
/// </summary>
public sealed class PaymentAttempt : Entity<PaymentAttemptId>
{
    private PaymentAttempt()
    {
    }

    internal PaymentAttempt(
        PaymentAttemptId id,
        int number,
        bool succeeded,
        string? detail,
        string? providerReference,
        DateTimeOffset attemptedAt)
        : base(id)
    {
        Number = number;
        Succeeded = succeeded;
        Detail = detail;
        ProviderReference = providerReference;
        AttemptedAt = attemptedAt;
    }

    public int Number { get; }

    public bool Succeeded { get; }

    public string? Detail { get; }

    public string? ProviderReference { get; }

    public DateTimeOffset AttemptedAt { get; }

    public PaymentStatus Outcome => Succeeded ? PaymentStatus.Succeeded : PaymentStatus.Failed;
}
