using MassTransit;

namespace Reservation.Api.Sagas;

/// <summary>
/// Data the saga remembers between messages. In production this is a row in the
/// Reservation database; this phase keeps it in memory so the flow is easy to read.
/// </summary>
public sealed class ReservationSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }

    public string CurrentState { get; set; } = string.Empty;

    public Guid TenantId { get; set; }

    public string Code { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string? ProviderReference { get; set; }

    public string? FailureReason { get; set; }

    public Guid? BookingTimeoutTokenId { get; set; }
}
