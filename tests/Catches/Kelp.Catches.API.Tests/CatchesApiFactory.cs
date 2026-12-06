using Dapr.Client;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Application.KnownTrips;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Catches.API.Tests;

/// <summary>
/// Runs the Catches API without a sidecar: <c>DaprClient</c> is a mock, events are POSTed straight to the
/// subscription endpoints, the outbox publisher is off so tests assert the outbox row, and the clock is fixed.
/// Trips is the <see cref="TripsLookup"/> mock, which knows no Trip until a test sets it up, and Conditions is the
/// <see cref="ConditionsLookup"/> mock, which answers nothing until a test sets it up.
/// </summary>
public class CatchesApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset ServerNow = new(2026, 6, 14, 6, 41, 18, TimeSpan.Zero);

    private readonly string _connectionString;

    public Mock<ITripsLookup> TripsLookup { get; } = new();

    public Mock<IConditionsLookup> ConditionsLookup { get; } = new();

    public CatchesApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:catchesdb", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DaprClient>();
            services.AddSingleton(new Mock<DaprClient>().Object);
            services.DisableOutboxPublisher();
            services.RemoveAll<ITripsLookup>();
            services.AddScoped(_ => TripsLookup.Object);
            services.RemoveAll<IConditionsLookup>();
            services.AddScoped(_ => ConditionsLookup.Object);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(ServerNow));
        });
    }

    private class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _now;

        public FixedTimeProvider(DateTimeOffset now)
        {
            _now = now;
        }

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
