using System.ComponentModel.DataAnnotations;
using Hms.Sample.Common;

namespace Hms.Sample.Features.Booking;

public sealed record NextSlotDto(DateOnly Date, string Time);

public sealed record DoctorCardDto(Guid Id, Guid ClinicId, string Name, string Title, string Specialty, decimal Fee, int SlotMinutes,
    IReadOnlyList<int> WorkDays, IReadOnlyList<string> Shifts, NextSlotDto? NextAvailable);

public sealed record ClinicDto(Guid Id, string Name, string Icon, string Color, IReadOnlyList<DoctorCardDto> Doctors);

/// <param name="Today">Today in Riyadh, so the browser never has to guess the clinic's calendar day.</param>
public sealed record BookingLookups(DateOnly Today, IReadOnlyList<ClinicDto> Clinics);

/// <summary>One day in the 14-day strip.</summary>
public sealed record DayDto(DateOnly Date, bool IsWorkingDay, int FreeSlots, int TotalSlots);

public sealed record SlotDto(string Time, string End, SlotState State);

public sealed record PeriodDto(string Start, string End, string SelfBookingClosesAt, bool IsClosedForSelfBooking, IReadOnlyList<SlotDto> Slots);

/// <param name="AsOf">Riyadh time the grid was computed at (the screen shows it and refreshes every minute).</param>
public sealed record DaySlotsDto(Guid DoctorId, DateOnly Date, bool IsWorkingDay, int SlotMinutes, int CutoffMinutes, string AsOf, IReadOnlyList<PeriodDto> Periods);

public sealed record BookAppointmentRequest(
    Guid DoctorId,
    DateOnly Date,
    [Required(ErrorMessage = "اختر وقت الموعد"), RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "صيغة الوقت غير صحيحة")] string Time,
    [Required(ErrorMessage = "اكتب اسم المريض"), StringLength(80, MinimumLength = 3, ErrorMessage = "اسم المريض من 3 إلى 80 حرفًا")] string PatientName,
    [Required(ErrorMessage = "اكتب رقم الجوال"), SaudiMobile] string Mobile);

public sealed record BookingConfirmationDto(Guid Id, string Number, string ClinicName, string DoctorName, DateOnly Date, string Time, string EndTime,
    string PatientName, string Mobile, decimal Fee);
