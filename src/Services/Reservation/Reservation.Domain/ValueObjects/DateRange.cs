using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;

namespace TravelHub.Reservation.Domain.ValueObjects;

/// <summary>Start and end of a stay or a flight. The end must be after the start.</summary>
public sealed class DateRange : ValueObject
{
    // Required by EF Core materialization.
    private DateRange()
    {
    }

    private DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; private set; }

    public DateTimeOffset End { get; private set; }

    public TimeSpan Duration => End - Start;

    public static DateRange Create(DateTimeOffset start, DateTimeOffset end)
    {
        if (end <= start)
        {
            throw DomainException.Create(
                "date_range.invalid",
                "The end of a date range must be after its start.");
        }

        return new DateRange(start, end);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Start;
        yield return End;
    }
}
