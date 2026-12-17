using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Hms.Sample.Common;
using Hms.Sample.Data;
using Hms.Sample.Features.Booking;

var builder = WebApplication.CreateBuilder(args);

// SQL Server when a connection string is set, otherwise an in-memory store so the sample runs with zero setup.
var cs = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (string.IsNullOrWhiteSpace(cs)) o.UseInMemoryDatabase("hms-sample");
    else o.UseSqlServer(cs);
});

// Optional "Demo:Now" (Riyadh local, e.g. 2026-12-17T12:47) starts the clock at a chosen moment to show the 15-minute cut-off.
var demoNow = builder.Configuration["Demo:Now"];
builder.Services.AddSingleton(string.IsNullOrWhiteSpace(demoNow) ? TimeProvider.System : ShiftedClock.StartingAt(DateTime.Parse(demoNow)));
builder.Services.AddSingleton<SlotGenerator>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5173"])
    .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    await DbSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
}

app.UseExceptionHandler();
app.UseAppErrors();
app.UseCors();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();

/// <summary>Exposed for the integration tests (WebApplicationFactory).</summary>
public partial class Program;
