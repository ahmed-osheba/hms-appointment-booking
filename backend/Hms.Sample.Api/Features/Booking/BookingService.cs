using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Hms.Sample.Common;
using Hms.Sample.Data;
using Hms.Sample.Domain;

namespace Hms.Sample.Features.Booking;

public sealed class BookingService(AppDbContext db, SlotGenerator generator, TimeProvider clock)
{
    /// <summary>Patients can book from today up to 13 days ahead.</summary>
    public const int HorizonDays = 14;

    public async Task<BookingLookups> LookupsAsync(CancellationToken ct)
    {
        var clinics = await db.Clinics.AsNoTracking().Include(c => c.Doctors).ThenInclude(d => d.Periods)
            .OrderBy(c => c.SortOrder).ToListAsync(ct);
        var today = clock.RiyadhToday();
        var booked = await BookedAsync(null, today, today.AddDays(HorizonDays - 1), ct);

        return new BookingLookups(today, clinics.Select(c => new ClinicDto(c.Id, c.Name, c.Icon, c.Color,
            c.Doctors.OrderBy(d => d.Name).Select(d => new DoctorCardDto(
                d.Id, c.Id, d.Name, d.Title, d.Specialty, d.Fee, d.SlotMinutes,
                d.Periods.Select(p => (int)p.Day).Distinct().Order().ToList(),
                d.Periods.Select(p => $"{p.Start:HH\\:mm}–{p.End:HH\\:mm}").Distinct().Order().ToList(),
                NextAvailable(d, today, booked))).ToList())).ToList());
    }

    public async Task<IReadOnlyList<DayDto>> DaysAsync(Guid doctorId, CancellationToken ct)
    {
        var doctor = await FindDoctorAsync(doctorId, ct);
        var today = clock.RiyadhToday();
        var booked = await BookedAsync(doctorId, today, today.AddDays(HorizonDays - 1), ct);
        return Enumerable.Range(0, HorizonDays).Select(i =>
        {
            var date = today.AddDays(i);
            var slots = Build(doctor, date, booked).SelectMany(p => p.Slots).ToList();
            return new DayDto(date, slots.Count > 0, slots.Count(s => s.State == SlotState.Free), slots.Count);
        }).ToList();
    }

    public async Task<DaySlotsDto> SlotsAsync(Guid doctorId, DateOnly date, CancellationToken ct)
    {
        var doctor = await FindDoctorAsync(doctorId, ct);
        EnsureInHorizon(date);
        var periods = Build(doctor, date, await BookedAsync(doctorId, date, date, ct));
        return new DaySlotsDto(doctor.Id, date, periods.Count > 0, doctor.SlotMinutes, SlotGenerator.CutoffMinutes,
            clock.RiyadhNow().ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture),
            periods.Select(p => new PeriodDto(Hm(p.Start), Hm(p.End), Hm(p.SelfBookingClosesAt), p.IsClosedForSelfBooking,
                p.Slots.Select(s => new SlotDto(Hm(s.Start), Hm(s.End), s.State)).ToList())).ToList());
    }

    public async Task<BookingConfirmationDto> BookAsync(BookAppointmentRequest r, CancellationToken ct)
    {
        var doctor = await db.Doctors.Include(d => d.Clinic).Include(d => d.Periods).FirstOrDefaultAsync(d => d.Id == r.DoctorId, ct)
            ?? throw new AppException("اختر الطبيب", field: "doctorId");
        EnsureInHorizon(r.Date);
        var time = TimeOnly.ParseExact(r.Time, "HH:mm", CultureInfo.InvariantCulture);
        var mobile = SaudiMobile.Normalize(r.Mobile)!; // already validated by [SaudiMobile]

        // Re-check the slot on the server: the grid the patient saw may be a few minutes old.
        var periods = Build(doctor, r.Date, await BookedAsync(doctor.Id, r.Date, r.Date, ct));
        var (period, slot) = periods.SelectMany(p => p.Slots.Select(s => (p, s))).FirstOrDefault(x => x.s.Start == time);
        if (slot is null) throw new AppException("الوقت المختار ليس ضمن مواعيد عمل الطبيب في هذا اليوم", field: "time");
        switch (slot.State)
        {
            case SlotState.Booked:
                throw new AppException("هذا الموعد اتحجز للتو، اختر وقتًا آخر", StatusCodes.Status409Conflict, "time");
            case SlotState.Past:
                throw new AppException("وقت هذا الموعد فات، اختر وقتًا لاحقًا", field: "time");
            case SlotState.Closed:
                throw new AppException($"أُغلق الحجز الذاتي لهذه الفترة الساعة {Hm(period.SelfBookingClosesAt)} (قبل نهايتها بـ {SlotGenerator.CutoffMinutes} دقيقة). للحجز تواصل مع الاستقبال.", field: "time");
        }

        // One upcoming booking per mobile number with the same doctor.
        var now = clock.RiyadhNow();
        var nowDate = DateOnly.FromDateTime(now);
        var nowTime = TimeOnly.FromDateTime(now);
        var existing = await db.Appointments.AsNoTracking()
            .Where(a => a.DoctorId == doctor.Id && a.Mobile == mobile && a.Status == AppointmentStatus.Confirmed
                        && (a.Date > nowDate || (a.Date == nowDate && a.EndTime > nowTime)))
            .OrderBy(a => a.Date).ThenBy(a => a.StartTime).FirstOrDefaultAsync(ct);
        if (existing is not null)
            throw new AppException($"هذا الرقم لديه حجز قادم مع {doctor.Name} يوم {existing.Date:yyyy/MM/dd} الساعة {Hm(existing.StartTime)} (رقم {existing.Number}). يُسمح بحجز قادم واحد فقط مع نفس الطبيب.",
                StatusCodes.Status409Conflict, "mobile");

        var appt = new Appointment
        {
            DoctorId = doctor.Id, Date = r.Date, StartTime = slot.Start, EndTime = slot.End,
            PatientName = r.PatientName.Trim(), Mobile = mobile,
            Sequence = (await db.Appointments.MaxAsync(a => (long?)a.Sequence, ct) ?? 0) + 1,
        };
        appt.Number = $"BK-{now.Year}-{appt.Sequence:D6}";
        db.Appointments.Add(appt);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            // The filtered unique index lost a race with another booking for the same slot.
            throw new AppException("هذا الموعد اتحجز للتو، اختر وقتًا آخر", StatusCodes.Status409Conflict, "time");
        }

        return new BookingConfirmationDto(appt.Id, appt.Number, doctor.Clinic?.Name ?? "", doctor.Name, appt.Date,
            Hm(appt.StartTime), Hm(appt.EndTime), appt.PatientName, appt.Mobile, doctor.Fee);
    }

    private IReadOnlyList<PeriodSlots> Build(Doctor d, DateOnly date, ILookup<(Guid, DateOnly), TimeOnly> booked) =>
        generator.Build(date,
            d.Periods.Where(p => p.Day == date.DayOfWeek).Select(p => new WorkPeriod(p.Start, p.End)),
            d.SlotMinutes,
            booked[(d.Id, date)].ToHashSet());

    private NextSlotDto? NextAvailable(Doctor d, DateOnly today, ILookup<(Guid, DateOnly), TimeOnly> booked)
    {
        for (var i = 0; i < HorizonDays; i++)
        {
            var date = today.AddDays(i);
            var free = Build(d, date, booked).SelectMany(p => p.Slots).FirstOrDefault(s => s.State == SlotState.Free);
            if (free is not null) return new NextSlotDto(date, Hm(free.Start));
        }
        return null;
    }

    private async Task<ILookup<(Guid, DateOnly), TimeOnly>> BookedAsync(Guid? doctorId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var rows = await db.Appointments.AsNoTracking()
            .Where(a => a.Status == AppointmentStatus.Confirmed && a.Date >= from && a.Date <= to && (doctorId == null || a.DoctorId == doctorId))
            .Select(a => new { a.DoctorId, a.Date, a.StartTime }).ToListAsync(ct);
        return rows.ToLookup(a => (a.DoctorId, a.Date), a => a.StartTime);
    }

    private async Task<Doctor> FindDoctorAsync(Guid id, CancellationToken ct) =>
        await db.Doctors.AsNoTracking().Include(d => d.Periods).FirstOrDefaultAsync(d => d.Id == id, ct)
        ?? throw new AppException("الطبيب غير موجود", StatusCodes.Status404NotFound);

    private void EnsureInHorizon(DateOnly date)
    {
        var today = clock.RiyadhToday();
        if (date < today || date > today.AddDays(HorizonDays - 1))
            throw new AppException($"الحجز متاح من اليوم ولمدة {HorizonDays} يومًا فقط", field: "date");
    }

    private static string Hm(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
}
