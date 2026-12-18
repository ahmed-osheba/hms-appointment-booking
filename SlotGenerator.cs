using Hms.Sample.Common;

namespace Hms.Sample.Features.Booking;

public enum SlotState { Free, Booked, Closed, Past }

public sealed record WorkPeriod(TimeOnly Start, TimeOnly End);

public sealed record Slot(TimeOnly Start, TimeOnly End, SlotState State);

/// <param name="SelfBookingClosesAt">Self-booking for this period stops at this time (period end − cut-off).</param>
/// <param name="IsClosedForSelfBooking">True once "now" has reached <paramref name="SelfBookingClosesAt"/> on that day.</param>
public sealed record PeriodSlots(TimeOnly Start, TimeOnly End, TimeOnly SelfBookingClosesAt, bool IsClosedForSelfBooking, IReadOnlyList<Slot> Slots);

/// <summary>
/// Turns a doctor's working periods for one day into bookable slots. Pure: no database, the only input from the
/// outside world is the injected clock, read in Asia/Riyadh time.
/// <list type="bullet">
/// <item>Slots run from the period start in steps of the doctor's slot length; a trailing piece shorter than a slot is dropped.</item>
/// <item>A slot that has already started is <see cref="SlotState.Past"/>.</item>
/// <item>Self-booking for a period closes <see cref="CutoffMinutes"/> minutes before the period end; after that its
/// remaining slots are <see cref="SlotState.Closed"/> (reception can still book them from the desk screen).</item>
/// <item>A slot with a confirmed appointment is <see cref="SlotState.Booked"/>, whatever the time.</item>
/// </list>
/// </summary>
public sealed class SlotGenerator(TimeProvider clock)
{
    public const int CutoffMinutes = 15;

    public IReadOnlyList<PeriodSlots> Build(DateOnly date, IEnumerable<WorkPeriod> periods, int slotMinutes, IReadOnlySet<TimeOnly> booked)
    {
        if (slotMinutes is < 5 or > 240) throw new ArgumentOutOfRangeException(nameof(slotMinutes), "Slot length must be 5–240 minutes.");
        var now = clock.RiyadhNow();
        var length = TimeSpan.FromMinutes(slotMinutes);
        var result = new List<PeriodSlots>();

        foreach (var p in periods.OrderBy(p => p.Start))
        {
            if (p.End <= p.Start) throw new ArgumentException($"Working period {p.Start}–{p.End} ends before it starts.", nameof(periods));

            var closesAt = p.End.Add(TimeSpan.FromMinutes(-CutoffMinutes));
            if (closesAt < p.Start) closesAt = p.Start;
            var closed = now >= date.ToDateTime(closesAt);

            var slots = new List<Slot>();
            for (var start = p.Start; p.End.ToTimeSpan() - start.ToTimeSpan() >= length; start = start.Add(length))
            {
                var end = start.Add(length);
                var state = booked.Contains(start) ? SlotState.Booked
                    : date.ToDateTime(start) <= now ? SlotState.Past
                    : closed ? SlotState.Closed
                    : SlotState.Free;
                slots.Add(new Slot(start, end, state));
            }
            result.Add(new PeriodSlots(p.Start, p.End, closesAt, closed, slots));
        }
        return result;
    }
}
