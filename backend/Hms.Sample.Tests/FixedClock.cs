namespace Hms.Sample.Tests;

/// <summary>A clock frozen at a Riyadh wall-clock moment (UTC+3), so tests never depend on when they run.</summary>
public sealed class FixedClock(DateTimeOffset utcNow) : TimeProvider
{
    public static FixedClock AtRiyadh(int y, int m, int d, int hour, int minute) =>
        new(new DateTimeOffset(y, m, d, hour, minute, 0, TimeSpan.FromHours(3)));

    public override DateTimeOffset GetUtcNow() => utcNow.ToUniversalTime();
}
