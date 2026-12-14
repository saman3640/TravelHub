using Wallet.Application.Abstractions;

namespace Wallet.Infrastructure.Payments;

/// <summary>
/// A deterministic stand-in for a real gateway. Amounts that end in .99 are declined,
/// so a failure path is testable without the network. A real provider implements
/// IPaymentProvider and maps its own status codes; nothing else changes.
/// </summary>
public sealed class SimulatedPaymentProvider : IPaymentProvider
{
    public string Name => "simulated";

    public Task<PaymentProviderResult> ChargeAsync(PaymentCharge charge, CancellationToken cancellationToken)
    {
        var declined = decimal.Round(charge.Amount, 2) % 1m == 0.99m;

        return Task.FromResult(declined
            ? new PaymentProviderResult(false, null, "The simulator declines amounts that end in .99.")
            : new PaymentProviderResult(true, "SIM-" + charge.PaymentId.ToString("N")[..12].ToUpperInvariant(), null));
    }
}
