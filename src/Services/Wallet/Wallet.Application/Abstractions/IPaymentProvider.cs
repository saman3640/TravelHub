namespace Wallet.Application.Abstractions;

public sealed record PaymentCharge(Guid PaymentId, Guid TenantId, decimal Amount, string Currency);

public sealed record PaymentProviderResult(bool Succeeded, string? ProviderReference, string? FailureReason);

/// <summary>
/// A payment provider. The only implementation is a simulator; a real gateway implements
/// this same interface without a change in Application or Domain.
/// </summary>
public interface IPaymentProvider
{
    string Name { get; }

    Task<PaymentProviderResult> ChargeAsync(PaymentCharge charge, CancellationToken cancellationToken);
}
