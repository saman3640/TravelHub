namespace TravelHub.Reservation.Domain.Ids;

public readonly record struct ReservationId(Guid Value)
{
    public static ReservationId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct ReservationItemId(Guid Value)
{
    public static ReservationItemId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
