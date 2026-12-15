using System.Diagnostics;
using System.Diagnostics.Metrics;
using BuildingBlocks.Observability;

namespace BuildingBlocks.UnitTests;

public sealed class ObservabilityTests
{
    [Fact]
    public void Given_a_meter_listener_When_a_reservation_is_counted_Then_the_measurement_is_visible()
    {
        long total = 0;
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, current) =>
            {
                if (instrument.Meter.Name == TravelHubDiagnostics.MeterName)
                {
                    current.EnableMeasurementEvents(instrument);
                }
            },
        };
        listener.SetMeasurementEventCallback<long>((instrument, measurement, _, _) =>
        {
            if (instrument.Name == "travelhub.reservations.created")
            {
                total += measurement;
            }
        });
        listener.Start();

        TravelHubMetrics.ReservationsCreated.Add(1);
        TravelHubMetrics.ReservationsCreated.Add(1);

        Assert.Equal(2, total);
    }

    [Fact]
    public void Given_an_activity_listener_When_a_reservation_span_is_started_Then_it_is_recorded_with_tags()
    {
        Activity? captured = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == TravelHubDiagnostics.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => captured = activity,
        };
        ActivitySource.AddActivityListener(listener);

        using (var activity = TravelHubDiagnostics.ActivitySource.StartActivity("reservation.create"))
        {
            activity?.SetTag("reservation.code", "RES-1");
        }

        Assert.NotNull(captured);
        Assert.Equal("reservation.create", captured!.DisplayName);
        Assert.Equal("RES-1", captured.GetTagItem("reservation.code"));
    }
}
