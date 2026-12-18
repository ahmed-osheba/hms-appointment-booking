# Shifa HMS — Appointment Booking by Time Slots

**Shifa (شفاء)** is a multi-tenant SaaS for hospitals, medical complexes and clinics: time-slot and queue booking,
reception and a waiting-room display, nursing vitals, the doctor's encounter screen with e-prescriptions, billing and
collections, Arabic A4/thermal printing, reports, and a patient PWA — each facility with its own branches, doctors,
schedules, services and users.

<!-- ![Appointment booking screen](docs/screenshots/screen.png) -->

## What this repo shows

One screen of the product — **«حجز موعد» (book an appointment)** — the patient / front-desk self-booking flow, plus
the thin API behind it:

1. Pick a **clinic**, then a **doctor** (fee, slot length, working days and the next free slot on each card).
2. Pick a **day** from a 14-day strip that shows free slots per day and days off.
3. Pick a **time**: the API builds that doctor's slots for the day from the working periods
   (e.g. 09:00–13:00 and 17:00–21:00, slot length per doctor) and marks each one *free*, *booked*, *closed* or *past*.
4. Enter the patient's name and Saudi mobile, confirm, and get a booking number such as `BK-2026-000123`.

<!-- ![Booking confirmed](docs/screenshots/screen-2.png) -->

### Engineering points

- **Pure, unit-tested slot engine** — [`SlotGenerator`](backend/Hms.Sample.Api/Features/Booking/SlotGenerator.cs) has no
  database access; its only outside input is an injected `TimeProvider`, read in **Asia/Riyadh** time, so the server's
  own time zone never leaks into booking rules. Tests freeze the clock and cover period boundaries, slot length,
  trailing partial slots, booked and past slots, and the cut-off.
- **Business rules enforced on the server**, not just in the UI:
  - self-booking for a period **closes 15 minutes before the period end** (reception can still book from its own screen;
    here closed slots are disabled with a tooltip that says why);
  - slots that already started can't be booked;
  - one mobile number may hold **only one upcoming booking with the same doctor**;
  - booking is open from today for 14 days.
- **Double booking** of a slot returns `409 Conflict`; on SQL Server a filtered unique index
  `(DoctorId, Date, StartTime) WHERE Status = 'Confirmed'` is the last line of defence against a race.
- **Saudi mobile validation** (`05xxxxxxxx`, also `+966…`, `00966…` and Arabic-Indic digits) as a reusable
  DataAnnotations attribute, mirrored in the browser.
- Arabic validation and business-rule messages returned as RFC 7807 problem details.
- The screen refreshes the grid every minute (past and closed slots change with the clock) and recovers when the
  chosen slot was taken by someone else in the meantime.

## Tech stack

- **API:** ASP.NET Core 8 (controllers), EF Core 8 — SQL Server, or EF InMemory with zero setup; `TimeProvider`
- **Web:** React 18 + TypeScript (strict) + Vite, Mantine 7, TanStack Query, Tabler icons, Cairo font, RTL Arabic
- **Tests:** xUnit — unit tests + `WebApplicationFactory` integration tests

## Project structure

```
backend/
  HmsSample.sln
  Hms.Sample.Api/
    Common/          AppException → problem details, RiyadhTime, SaudiMobile (+ validation attribute)
    Domain/          Clinic, Doctor, WorkingPeriod, Appointment
    Data/            AppDbContext, DbSeeder (fictional clinics, doctors and bookings)
    Features/Booking/
      SlotGenerator.cs       pure slot engine (periods → slots → free/booked/closed/past)
      BookingService.cs      lookups, 14-day strip, day grid, booking rules
      BookingContracts.cs    request/response records with Arabic validation
      BookingController.cs   GET clinics · GET doctors/{id}/days · GET doctors/{id}/slots · POST appointments
    Program.cs
  Hms.Sample.Tests/
    SlotGeneratorTests.cs    SaudiMobileTests.cs    BookingApiTests.cs    TestApp.cs    FixedClock.cs
frontend/
  src/
    BookingPage.tsx          the screen: clinic → doctor → day → time → patient → confirmation
    components/              Header, Pickers, DateStrip, SlotBoard, BookingPanel, common
    lib/                     api client (typed), formatting (Arabic dates, 12-hour times, mobile)
docs/screenshots/
```

## Run it

```bash
# API — http://localhost:5080 (in-memory database, seeded on start)
cd backend && dotnet run --project Hms.Sample.Api

# Web — http://localhost:5173 (proxies /api to the API)
cd frontend && npm install && npm run dev
```

To see the 15-minute cut-off at any hour, start the API with the clock moved to a chosen Riyadh time:

```bash
cd backend && Demo__Now=2026-12-17T12:47 dotnet run --project Hms.Sample.Api
```

### SQL Server (optional)

Copy `backend/Hms.Sample.Api/appsettings.Development.example.json` to `appsettings.Development.json` and set
`ConnectionStrings:Default`. The database is created and seeded on first run.

## Tests

```bash
cd backend && dotnet test
```

The integration tests run the real API in memory with the clock frozen at a known Riyadh moment, and cover getting
slots, booking, double booking (409), the cut-off, invalid mobile numbers, one upcoming booking per doctor, and the
14-day window.

---

This repository is a deliberately small excerpt of a larger private product; the rest of the system is not published.
All clinics, doctors, patients and phone numbers in the seed data are fictional.

**Author:** Ahmed Osheba — https://ahmedosheba.com

## License

All rights reserved. Published for portfolio viewing only; no permission is granted to copy or reuse this code. See [LICENSE](LICENSE).
