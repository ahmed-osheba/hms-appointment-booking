using Microsoft.AspNetCore.Mvc;

namespace Hms.Sample.Features.Booking;

[ApiController, Route("api/booking")]
public sealed class BookingController(BookingService booking) : ControllerBase
{
    /// <summary>Today (Riyadh) plus clinics with their doctors (fee, slot length, shifts, next free slot).</summary>
    [HttpGet("clinics")]
    public Task<BookingLookups> Clinics(CancellationToken ct) => booking.LookupsAsync(ct);

    /// <summary>The 14-day strip: working day or not, and how many slots are still free.</summary>
    [HttpGet("doctors/{doctorId:guid}/days")]
    public Task<IReadOnlyList<DayDto>> Days(Guid doctorId, CancellationToken ct) => booking.DaysAsync(doctorId, ct);

    /// <summary>The slot grid of one doctor on one day, grouped by working period.</summary>
    [HttpGet("doctors/{doctorId:guid}/slots")]
    public Task<DaySlotsDto> Slots(Guid doctorId, [FromQuery] DateOnly date, CancellationToken ct) => booking.SlotsAsync(doctorId, date, ct);

    [HttpPost("appointments")]
    public async Task<ActionResult<BookingConfirmationDto>> Book(BookAppointmentRequest req, CancellationToken ct)
    {
        var dto = await booking.BookAsync(req, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }
}
