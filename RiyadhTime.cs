namespace Hms.Sample.Common;

/// <summary>
/// Clinic schedules are wall-clock times in Saudi Arabia. Everything that compares "now" with a slot goes through here,
/// so the server's own time zone (often UTC in the cloud) never leaks into booking rules.
/// </summary>
public static class RiyadhTime
{
    public static readonly TimeZoneInfo Zone = FindZone();

    /// <summary>Current local date-time in Asia/Riyadh for the given clock.</summary>
    public static DateTime RiyadhNow(this TimeProvider clock) =>
        TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, Zone);

    public static DateOnly RiyadhToday(this TimeProvider clock) => DateOnly.FromDateTime(clock.RiyadhNow());

    private static TimeZoneInfo FindZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Riyadh"); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Saudi Arabia is UTC+3 all year (no daylight saving), so a fixed offset is an exact fallback.
            return TimeZoneInfo.CreateCustomTimeZone("Asia/Riyadh", TimeSpan.FromHours(3), "Asia/Riyadh", "Asia/Riyadh");
        }
    }
}

/// <summary>A clock that runs normally but starts from a chosen moment (config <c>Demo:Now</c>), used to demo the cut-off rule.</summary>
public sealed class ShiftedClock(TimeProvider inner, TimeSpan shift) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow() + shift;

    public static TimeProvider StartingAt(DateTime riyadhLocal)
    {
        var utc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(riyadhLocal, DateTimeKind.Unspecified), RiyadhTime.Zone);
        return new ShiftedClock(System, utc - System.GetUtcNow().UtcDateTime);
    }
}
