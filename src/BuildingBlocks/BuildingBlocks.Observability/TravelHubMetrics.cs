using System.Diagnostics.Metrics;

namespace BuildingBlocks.Observability;

/// <summary>
/// Business counters. The OTLP exporter sends them to the collector, which exposes them
/// to Prometheus as <c>travelhub_reservations_created_total</c> and so on.
/// </summary>
public static class TravelHubMetrics
{
    public static readonly Counter<long> ReservationsCreated = TravelHubDiagnostics.Meter.CreateCounter<long>(
        "travelhub.reservations.created",
        unit: "reservations",
        description: "Reservations accepted by the Reservation service.");

    public static readonly Counter<long> ReservationStatusChanges = TravelHubDiagnostics.Meter.CreateCounter<long>(
        "travelhub.reservations.status_changes",
        unit: "changes",
        description: "Reservation status changes, tagged with the new status.");

    public static readonly Counter<long> PaymentsCompleted = TravelHubDiagnostics.Meter.CreateCounter<long>(
        "travelhub.payments.completed",
        unit: "payments",
        description: "Payment completed events applied to a reservation.");
}
