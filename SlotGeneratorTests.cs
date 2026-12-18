using Hms.Sample.Features.Booking;

namespace Hms.Sample.Tests;

public class SlotGeneratorTests
{
    private static readonly DateOnly Day = new(2026, 12, 20);
    private static readonly HashSet<TimeOnly> NoneBooked = [];

    private static TimeOnly T(string hhmm) => TimeOnly.Parse(hhmm);
    private static WorkPeriod P(string start, string end) => new(T(start), T(end));

    /// <summary>Clock set the day before <see cref="Day"/>, so nothing on <see cref="Day"/> is past or closed.</summary>
    private static SlotGenerator DayBefore() => new(FixedClock.AtRiyadh(2026, 12, 19, 12, 0));
    private static SlotGenerator At(string hhmm) { var t = T(hhmm); return new(FixedClock.AtRiyadh(2026, 12, 20, t.Hour, t.Minute)); }

    [Fact]
    public void Slots_run_from_period_start_in_steps_of_the_slot_length()
    {
        var p = Assert.Single(DayBefore().Build(Day, [P("09:00", "13:00")], 20, NoneBooked));
        Assert.Equal(12, p.Slots.Count);
        Assert.Equal(T("09:00"), p.Slots[0].Start);
        Assert.Equal(T("09:20"), p.Slots[0].End);
        Assert.Equal(T("12:40"), p.Slots[^1].Start);
        Assert.Equal(T("13:00"), p.Slots[^1].End);
        Assert.All(p.Slots, s => Assert.Equal(SlotState.Free, s.State));
    }

    [Fact]
    public void A_trailing_piece_shorter_than_a_slot_is_dropped()
    {
        var p = Assert.Single(DayBefore().Build(Day, [P("09:00", "10:00")], 25, NoneBooked));
        Assert.Equal([T("09:00"), T("09:25")], p.Slots.Select(s => s.Start));
        Assert.Equal(T("09:50"), p.Slots[^1].End);
    }

    [Fact]
    public void Periods_come_back_in_time_order()
    {
        var periods = DayBefore().Build(Day, [P("17:00", "21:00"), P("09:00", "13:00")], 30, NoneBooked);
        Assert.Equal([T("09:00"), T("17:00")], periods.Select(p => p.Start));
        Assert.Equal(8, periods[1].Slots.Count);
    }

    [Fact]
    public void A_day_without_periods_has_no_slots()
        => Assert.Empty(DayBefore().Build(Day, [], 15, NoneBooked));

    [Fact]
    public void Booked_slots_are_marked_booked()
    {
        var p = Assert.Single(DayBefore().Build(Day, [P("09:00", "10:00")], 15, new HashSet<TimeOnly> { T("09:15"), T("09:45") }));
        Assert.Equal([SlotState.Free, SlotState.Booked, SlotState.Free, SlotState.Booked], p.Slots.Select(s => s.State));
    }

    [Fact]
    public void Slots_that_already_started_are_past()
    {
        var p = Assert.Single(At("10:05").Build(Day, [P("09:00", "12:00")], 20, NoneBooked));
        Assert.Equal(SlotState.Past, p.Slots.Single(s => s.Start == T("09:40")).State);
        Assert.Equal(SlotState.Past, p.Slots.Single(s => s.Start == T("10:00")).State);   // started 5 minutes ago
        Assert.Equal(SlotState.Free, p.Slots.Single(s => s.Start == T("10:20")).State);
    }

    [Fact]
    public void Now_is_read_in_Riyadh_time_not_utc()
    {
        // 06:20 UTC is 09:20 in Riyadh. Read as UTC, the 09:00 slot would still look free.
        var gen = new SlotGenerator(new FixedClock(new DateTimeOffset(2026, 12, 20, 6, 20, 0, TimeSpan.Zero)));
        var p = Assert.Single(gen.Build(Day, [P("09:00", "11:00")], 30, NoneBooked));
        Assert.Equal([SlotState.Past, SlotState.Free, SlotState.Free, SlotState.Free], p.Slots.Select(s => s.State));
    }

    [Fact]
    public void Self_booking_closes_15_minutes_before_the_period_end()
    {
        var p = Assert.Single(At("20:46").Build(Day, [P("17:00", "21:00")], 10, NoneBooked));
        Assert.True(p.IsClosedForSelfBooking);
        Assert.Equal(T("20:45"), p.SelfBookingClosesAt);
        Assert.Equal(SlotState.Past, p.Slots.Single(s => s.Start == T("20:40")).State);
        Assert.Equal(SlotState.Closed, p.Slots.Single(s => s.Start == T("20:50")).State);
    }

    [Fact]
    public void One_minute_before_the_cutoff_the_last_slot_is_still_free()
    {
        var p = Assert.Single(At("20:44").Build(Day, [P("17:00", "21:00")], 10, NoneBooked));
        Assert.False(p.IsClosedForSelfBooking);
        Assert.Equal(SlotState.Free, p.Slots.Single(s => s.Start == T("20:50")).State);
    }

    [Fact]
    public void The_cutoff_moment_itself_is_closed()
        => Assert.True(Assert.Single(At("20:45").Build(Day, [P("17:00", "21:00")], 10, NoneBooked)).IsClosedForSelfBooking);

    [Fact]
    public void Cutoff_of_one_period_does_not_close_the_next_one()
    {
        var periods = At("12:50").Build(Day, [P("09:00", "13:00"), P("17:00", "21:00")], 15, NoneBooked);
        Assert.True(periods[0].IsClosedForSelfBooking);
        Assert.False(periods[1].IsClosedForSelfBooking);
        Assert.All(periods[1].Slots, s => Assert.Equal(SlotState.Free, s.State));
    }

    [Fact]
    public void A_booked_slot_stays_booked_after_its_time_has_passed()
    {
        var p = Assert.Single(At("11:00").Build(Day, [P("09:00", "10:00")], 30, new HashSet<TimeOnly> { T("09:00") }));
        Assert.Equal([SlotState.Booked, SlotState.Past], p.Slots.Select(s => s.State));
    }

    [Fact]
    public void Every_slot_of_a_past_day_is_past()
    {
        var gen = new SlotGenerator(FixedClock.AtRiyadh(2026, 12, 21, 8, 0));
        Assert.All(Assert.Single(gen.Build(Day, [P("17:00", "21:00")], 30, NoneBooked)).Slots, s => Assert.Equal(SlotState.Past, s.State));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(300)]
    public void Rejects_an_unrealistic_slot_length(int minutes)
        => Assert.Throws<ArgumentOutOfRangeException>(() => DayBefore().Build(Day, [P("09:00", "13:00")], minutes, NoneBooked));

    [Fact]
    public void Rejects_a_period_that_ends_before_it_starts()
        => Assert.Throws<ArgumentException>(() => DayBefore().Build(Day, [P("13:00", "09:00")], 15, NoneBooked));
}
