namespace EquipmentBorrowing.Tests.Infrastructure;

/// <summary>
/// Documented fixed local calendar date "D" for every Lab 6 scenario.
/// 2026-11-10 is the same date the Lab 5 acceptance reference used.
/// </summary>
public static class TestData
{
    public static readonly DateOnly D = new(2026, 11, 10);
}

/// <summary>
/// Deterministic clock. Returns local midnight of the supplied date, using the same
/// construction as the API's EQUIPMENTBORROWING_CLOCK_DATE override.
/// </summary>
public sealed class FixedClock : TimeProvider
{
    private readonly DateTimeOffset _utcNow;

    public FixedClock(DateOnly localDate) => _utcNow = LocalMidnightUtc(localDate);

    public static DateTimeOffset LocalMidnightUtc(DateOnly localDate)
    {
        var local = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var offset = TimeZoneInfo.Local.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    public override DateTimeOffset GetUtcNow() => _utcNow;
}
