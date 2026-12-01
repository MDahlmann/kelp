using Dapr.Client;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Feed.API.Tests;

/// <summary>
/// Runs the Feed API without a sidecar: <c>DaprClient</c> is a mock, and events are POSTed straight to the
/// subscription endpoints.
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
        });
    }
}
