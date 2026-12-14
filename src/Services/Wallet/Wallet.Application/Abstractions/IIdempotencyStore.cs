namespace Wallet.Application.Abstractions;

/// <summary>
/// Runs a money operation at most once for one key. The store writes the key before the
/// operation starts, so two concurrent requests cannot both run it.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Returns the stored answer when this key was already completed. Otherwise it runs
    /// the operation, stores its answer and returns it.
    /// </summary>
    Task<string> ExecuteAsync(
        string scope,
        string key,
        string requestHash,
        Func<Task<string>> operation,
        CancellationToken cancellationToken);
}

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
