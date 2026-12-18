using Microsoft.EntityFrameworkCore;
using Hms.Sample.Common;
using Hms.Sample.Domain;

namespace Hms.Sample.Data;

/// <summary>Fictional demo data so the sample runs with zero setup: 3 clinics, 5 doctors, and some bookings this week.</summary>
public static class DbSeeder
{
    private static readonly DayOfWeek[] SunToThu = [DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday];

    public static async Task SeedAsync(AppDbContext db, TimeProvider clock)
    {
        if (await db.Clinics.AnyAsync()) return;

        var internal_ = new Clinic { SortOrder = 1, Name = "عيادة الباطنة", Icon = "heartbeat", Color = "teal" };
        var kids = new Clinic { SortOrder = 2, Name = "عيادة الأطفال", Icon = "baby", Color = "pink" };
        var dental = new Clinic { SortOrder = 3, Name = "عيادة الأسنان", Icon = "dental", Color = "indigo" };

        internal_.Doctors.Add(Doc("د. نواف القحطاني", "استشاري", "باطنة وسكري", 300, 20, SunToThu, ("09:00", "13:00"), ("17:00", "21:00")));
        internal_.Doctors.Add(Doc("د. هالة السبيعي", "أخصائية", "باطنة عامة", 200, 15,
            [DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday], ("16:00", "22:00")));
        kids.Doctors.Add(Doc("د. مازن الشهري", "استشاري", "طب الأطفال وحديثي الولادة", 250, 10, SunToThu, ("09:00", "13:00"), ("17:00", "21:00")));
        kids.Doctors.Add(Doc("د. ريم الدوسري", "أخصائية", "طب الأطفال", 180, 15,
            [DayOfWeek.Saturday, DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday], ("10:00", "14:00"), ("18:00", "22:00")));
        dental.Doctors.Add(Doc("د. فيصل الغامدي", "استشاري", "تقويم وعلاج الأسنان", 350, 30, SunToThu, ("16:00", "22:00")));

        db.Clinics.AddRange(internal_, kids, dental);
        SeedBookings(db, [.. internal_.Doctors, .. kids.Doctors, .. dental.Doctors], clock);
        await db.SaveChangesAsync();
    }

    private static Doctor Doc(string name, string title, string specialty, decimal fee, int slot, DayOfWeek[] days, params (string Start, string End)[] periods)
    {
        var d = new Doctor { Name = name, Title = title, Specialty = specialty, Fee = fee, SlotMinutes = slot };
        foreach (var day in days)
            foreach (var (s, e) in periods)
                d.Periods.Add(new WorkingPeriod { Day = day, Start = TimeOnly.Parse(s), End = TimeOnly.Parse(e) });
        return d;
    }

    /// <summary>Fills part of the next 7 days (busier today, quieter later) so the slot grid looks like a real week.</summary>
    private static void SeedBookings(AppDbContext db, IReadOnlyList<Doctor> doctors, TimeProvider clock)
    {
        string[] names = ["سارة المطيري", "خالد الزهراني", "منيرة العنزي", "عبدالرحمن الشمري", "لمى الحربي", "تركي البقمي",
                          "نورة الرشيدي", "سلطان العمري", "جود السهلي", "بندر المالكي", "شهد الجهني", "ماجد الخثعمي"];
        var rnd = new Random(2026);
        var today = clock.RiyadhToday();
        var seq = 100L;

        for (var day = 0; day < 7; day++)
        {
            var date = today.AddDays(day);
            var ratio = day == 0 ? 0.55 : day < 3 ? 0.4 : 0.22;
            foreach (var d in doctors)
                foreach (var p in d.Periods.Where(p => p.Day == date.DayOfWeek))
                    for (var t = p.Start; p.End.ToTimeSpan() - t.ToTimeSpan() >= TimeSpan.FromMinutes(d.SlotMinutes); t = t.AddMinutes(d.SlotMinutes))
                    {
                        if (rnd.NextDouble() > ratio) continue;
                        seq++;
                        db.Appointments.Add(new Appointment
                        {
                            DoctorId = d.Id, Date = date, StartTime = t, EndTime = t.AddMinutes(d.SlotMinutes),
                            PatientName = names[rnd.Next(names.Length)],
                            Mobile = $"05000{seq:D5}", // obviously fake numbers, one per booking
                            Sequence = seq, Number = $"BK-{date.Year}-{seq:D6}",
                        });
                    }
        }
    }
}
