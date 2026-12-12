namespace TravelHub.Reservation.Domain.Enums;

/// <summary>
/// Allowed transitions: Pending -> Confirmed, Pending -> Failed, Pending -> Cancelled.
/// Nothing leaves Confirmed, Failed or Cancelled.
/// </summary>
public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    Failed = 2,
    Cancelled = 3,
}
