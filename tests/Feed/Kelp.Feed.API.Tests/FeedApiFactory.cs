using Dapr.Client;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Feed.API.Tests;

/// <summary>
/// Runs the Feed API without a sidecar: <c>DaprClient</c> is a mock, events are POSTed straight to the subscription
/// endpoints, and the outbox publisher is off so tests assert the outbox row.
/// </summary>
public class FeedApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public FeedApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:feeddb", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DaprClient>();
            services.AddSingleton(new Mock<DaprClient>().Object);
            services.DisableOutboxPublisher();
        });
    }
}
