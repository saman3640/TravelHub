namespace TravelHub.Wallet.Domain.Enums;

/// <summary>Lifecycle of one payment. A failed payment is final; a retry is a new payment.</summary>
public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
}

/// <summary>The configured provider. Only the simulator is real in this project.</summary>
public enum PaymentProviderKind
{
    Simulated = 0,
}
