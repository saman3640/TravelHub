namespace BuildingBlocks.Testing;

/// <summary>
/// Deterministic TimeProvider for tests. Domain code takes TimeProvider from DI,
/// so tests control time instead of sleeping or depending on DateTime.UtcNow.
/// </summary>
public sealed class TestTimeProvider : TimeProvider
{
    private DateTimeOffset _utcNow;

    public TestTimeProvider(DateTimeOffset? start = null) =>
        _utcNow = start ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
}
