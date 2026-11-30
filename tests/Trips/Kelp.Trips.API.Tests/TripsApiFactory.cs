using Dapr.Client;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Trips.API.Tests;

/// <summary>
/// Runs the Trips API without a sidecar: <c>DaprClient</c> is a mock, the outbox publisher is off so tests assert the
/// outbox row, and the clock is fixed.
/// </summary>
public class TripsApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset ServerNow = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    private readonly string _connectionString;

    public TripsApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:tripsdb", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DaprClient>();
            services.AddSingleton(new Mock<DaprClient>().Object);
            services.DisableOutboxPublisher();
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
