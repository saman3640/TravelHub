namespace TravelHub.Wallet.Domain.Ids;

public readonly record struct PaymentId(Guid Value)
{
    public static PaymentId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct PaymentAttemptId(Guid Value)
{
    public static PaymentAttemptId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct IdempotencyRecordId(Guid Value)
{
    public static IdempotencyRecordId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
