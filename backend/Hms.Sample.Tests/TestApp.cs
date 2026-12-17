using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Hms.Sample.Tests;

/// <summary>
/// Runs the real API in memory (no connection string → in-memory database) with the clock frozen at
/// Wednesday 16 Dec 2026, 20:47 Riyadh — two minutes after the evening periods closed for self-booking.
/// </summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    public static readonly DateOnly Today = new(2026, 12, 16);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "");
        builder.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(FixedClock.AtRiyadh(2026, 12, 16, 20, 47)));
    }
}
