using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hms.Sample.Features.Booking;

namespace Hms.Sample.Tests;

/// <summary>End-to-end through HTTP. "Now" is Wednesday 16 Dec 2026, 20:47 Riyadh (see <see cref="TestApp"/>).</summary>
public class BookingApiTests(TestApp app) : IClassFixture<TestApp>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
    private static readonly DateOnly Thursday = TestApp.Today.AddDays(1);
    private readonly HttpClient _http = app.CreateClient();

    private async Task<DoctorCardDto> Doctor(string name)
    {
        var lookups = (await _http.GetFromJsonAsync<BookingLookups>("/api/booking/clinics", Json))!;
        return lookups.Clinics.SelectMany(c => c.Doctors).Single(d => d.Name.Contains(name));
    }

    private async Task<DaySlotsDto> Slots(Guid doctorId, DateOnly date) =>
        (await _http.GetFromJsonAsync<DaySlotsDto>($"/api/booking/doctors/{doctorId}/slots?date={date:yyyy-MM-dd}", Json))!;

    private async Task<string> FirstFree(Guid doctorId, DateOnly date) =>
        (await Slots(doctorId, date)).Periods.SelectMany(p => p.Slots).First(s => s.State == SlotState.Free).Time;

    private Task<HttpResponseMessage> Book(Guid doctorId, DateOnly date, string time, string mobile, string name = "مريض اختبار") =>
        _http.PostAsJsonAsync("/api/booking/appointments", new { doctorId, date = date.ToString("yyyy-MM-dd"), time, patientName = name, mobile });

    private static async Task<string> Title(HttpResponseMessage res) =>
        (await res.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString()!;

    [Fact]
    public async Task Lists_three_clinics_with_their_doctors()
    {
        var lookups = (await _http.GetFromJsonAsync<BookingLookups>("/api/booking/clinics", Json))!;
        var clinics = lookups.Clinics;
        Assert.Equal(TestApp.Today, lookups.Today);
        Assert.Equal(3, clinics.Count);
        Assert.Equal(5, clinics.Sum(c => c.Doctors.Count));
        var nawaf = clinics[0].Doctors.Single(d => d.Name.Contains("نواف"));
        Assert.Equal(300m, nawaf.Fee);
        Assert.Equal(["09:00–13:00", "17:00–21:00"], nawaf.Shifts);
        Assert.NotNull(nawaf.NextAvailable);
        Assert.True(nawaf.NextAvailable!.Date > TestApp.Today); // today's evening is already closed
    }

    [Fact]
    public async Task Returns_the_day_grid_grouped_by_working_period()
    {
        var doc = await Doctor("نواف");
        var day = await Slots(doc.Id, Thursday);

        Assert.True(day.IsWorkingDay);
        Assert.Equal(2, day.Periods.Count);
        Assert.All(day.Periods, p => Assert.Equal(12, p.Slots.Count));          // 4 hours / 20 minutes
        Assert.Equal("12:40", day.Periods[0].Slots[^1].Time);
        Assert.Equal("20:45", day.Periods[1].SelfBookingClosesAt);
        Assert.Contains(day.Periods.SelectMany(p => p.Slots), s => s.State == SlotState.Booked); // seeded bookings
    }

    [Fact]
    public async Task Today_after_the_cutoff_shows_closed_and_past_slots()
    {
        var doc = await Doctor("مازن"); // 10-minute slots, evening 17:00–21:00
        var evening = (await Slots(doc.Id, TestApp.Today)).Periods[1];

        Assert.True(evening.IsClosedForSelfBooking);
        Assert.Equal(SlotState.Closed, evening.Slots.Single(s => s.Time == "20:50").State);
        Assert.DoesNotContain(evening.Slots, s => s.State == SlotState.Free);
    }

    [Fact]
    public async Task Day_strip_covers_14_days_and_skips_days_off()
    {
        var doc = await Doctor("نواف"); // Sunday–Thursday
        var days = (await _http.GetFromJsonAsync<List<DayDto>>($"/api/booking/doctors/{doc.Id}/days", Json))!;
        Assert.Equal(14, days.Count);
        Assert.Equal(TestApp.Today, days[0].Date);
        Assert.False(days.Single(d => d.Date == new DateOnly(2026, 12, 18)).IsWorkingDay); // Friday
        Assert.Equal(0, days[0].FreeSlots);
    }

    [Fact]
    public async Task Books_a_free_slot_and_the_slot_becomes_booked()
    {
        var doc = await Doctor("هالة");
        var time = await FirstFree(doc.Id, Thursday.AddDays(2)); // Saturday

        var res = await Book(doc.Id, Thursday.AddDays(2), time, "+966 55 111 2233", "  ليان عبدالله  ");

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var ok = (await res.Content.ReadFromJsonAsync<BookingConfirmationDto>(Json))!;
        Assert.Matches(@"^BK-2026-\d{6}$", ok.Number);
        Assert.Equal(time, ok.Time);
        Assert.Equal("0551112233", ok.Mobile);
        Assert.Equal("ليان عبدالله", ok.PatientName);
        Assert.Equal("عيادة الباطنة", ok.ClinicName);
        var after = (await Slots(doc.Id, Thursday.AddDays(2))).Periods.SelectMany(p => p.Slots).Single(s => s.Time == time);
        Assert.Equal(SlotState.Booked, after.State);
    }

    [Fact]
    public async Task Booking_the_same_slot_twice_is_a_conflict()
    {
        var doc = await Doctor("فيصل");
        var time = await FirstFree(doc.Id, Thursday);

        Assert.Equal(HttpStatusCode.Created, (await Book(doc.Id, Thursday, time, "0552000001")).StatusCode);
        var second = await Book(doc.Id, Thursday, time, "0552000002");

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("اتحجز", await Title(second));
    }

    [Fact]
    public async Task Booking_after_the_self_booking_cutoff_is_rejected()
    {
        var doc = await Doctor("مازن");
        var res = await Book(doc.Id, TestApp.Today, "20:50", "0552000003");

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("20:45", await Title(res));
    }

    [Fact]
    public async Task A_slot_that_already_started_is_rejected()
    {
        var doc = await Doctor("مازن");
        var res = await Book(doc.Id, TestApp.Today, "09:00", "0552000004");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Theory]
    [InlineData("0112345678")]
    [InlineData("05512")]
    [InlineData("abc")]
    public async Task An_invalid_mobile_is_rejected_with_an_arabic_message(string mobile)
    {
        var doc = await Doctor("ريم");
        var res = await Book(doc.Id, Thursday, "10:00", mobile);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        Assert.Contains("05xxxxxxxx", body);
    }

    [Fact]
    public async Task A_patient_can_hold_only_one_upcoming_booking_with_the_same_doctor()
    {
        var doc = await Doctor("ريم");
        var other = await Doctor("فيصل");
        var t1 = await FirstFree(doc.Id, Thursday);
        Assert.Equal(HttpStatusCode.Created, (await Book(doc.Id, Thursday, t1, "0553000001")).StatusCode);

        var t2 = await FirstFree(doc.Id, Thursday);
        var again = await Book(doc.Id, Thursday, t2, "+966553000001"); // same number, written differently
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Contains("حجز قادم", await Title(again));

        var otherDoctor = await Book(other.Id, Thursday, await FirstFree(other.Id, Thursday), "0553000001");
        Assert.Equal(HttpStatusCode.Created, otherDoctor.StatusCode);
    }

    [Fact]
    public async Task Dates_outside_the_14_day_window_are_rejected()
    {
        var doc = await Doctor("نواف");
        var res = await _http.GetAsync($"/api/booking/doctors/{doc.Id}/slots?date={TestApp.Today.AddDays(14):yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("14", await Title(res));
    }

    [Fact]
    public async Task Unknown_doctor_is_not_found()
    {
        var res = await _http.GetAsync($"/api/booking/doctors/{Guid.NewGuid()}/days");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
