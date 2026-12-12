using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Testing;

namespace BuildingBlocks.UnitTests;

public class DomainPrimitivesTests
{
    [Fact]
    public void Entities_with_the_same_id_are_equal()
    {
        var id = MoneyTestAggregateId.New();
        var left = MoneyTestAggregate.Create(id);
        var right = MoneyTestAggregate.Create(id);

        Assert.Equal(left, right);
        Assert.True(left == right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Entities_with_different_ids_are_not_equal()
    {
        var left = MoneyTestAggregate.Create(MoneyTestAggregateId.New());
        var right = MoneyTestAggregate.Create(MoneyTestAggregateId.New());

        Assert.NotEqual(left, right);
        Assert.True(left != right);
    }

    [Fact]
    public void Raising_a_domain_event_increments_the_aggregate_version()
    {
        var clock = new TestTimeProvider();
        var aggregate = MoneyTestAggregate.Create(MoneyTestAggregateId.New());

        aggregate.Rename("Tehran Office", clock);

        Assert.Single(aggregate.DomainEvents);
        Assert.Equal(1, aggregate.Version);

        aggregate.ClearDomainEvents();
        Assert.Empty(aggregate.DomainEvents);

        // Version is state, so clearing the event list must not roll it back.
        Assert.Equal(1, aggregate.Version);
    }

    [Fact]
    public void Value_objects_compare_by_all_components()
    {
        var a = new TestAmount(100.50m, "IRR");
        var b = new TestAmount(100.50m, "IRR");
        var c = new TestAmount(100.50m, "USD");

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void An_empty_name_is_rejected_as_a_business_error()
    {
        var aggregate = MoneyTestAggregate.Create(MoneyTestAggregateId.New());

        var error = Assert.Throws<BuildingBlocks.Domain.Exceptions.DomainException>(
            () => aggregate.Rename("   ", new TestTimeProvider()));

        Assert.Equal("test.name_required", error.Code);
    }
}

public sealed record MoneyTestAggregateId(Guid Value)
{
    public static MoneyTestAggregateId New() => new(Guid.NewGuid());
}

public sealed record NameChanged(MoneyTestAggregateId AggregateId, string Name, DateTimeOffset OccurredOn)
    : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}

public sealed class MoneyTestAggregate : AggregateRoot<MoneyTestAggregateId>
{
    private MoneyTestAggregate(MoneyTestAggregateId id, string name)
        : base(id) => Name = name;

    public string Name { get; private set; } = string.Empty;

    public static MoneyTestAggregate Create(MoneyTestAggregateId id) => new(id, "Untitled");

    public void Rename(string name, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw BuildingBlocks.Domain.Exceptions.DomainException.Create(
                "test.name_required",
                "Name must not be empty.");
        }

        Name = name;
        RaiseDomainEvent(new NameChanged(Id, name, clock.GetUtcNow()));
    }
}

public sealed class TestAmount(decimal value, string currency) : ValueObject
{
    public decimal Value { get; } = value;

    public string Currency { get; } = currency;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
        yield return Currency;
    }
}
