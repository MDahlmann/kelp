using Dapr.Client;
using Kelp.Conditions.RefitInterfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Conditions.Tests;

/// <summary>
/// Runs the Conditions service without a sidecar or the internet: Open-Meteo and the Dapr state store are mocks.
/// </summary>
public class ConditionsApiFactory : WebApplicationFactory<Program>
{
    public Mock<IOpenMeteoForecastApi> OpenMeteo { get; } = new();
    public Mock<DaprClient> Dapr { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOpenMeteoForecastApi>();
            services.AddSingleton(OpenMeteo.Object);
            services.RemoveAll<DaprClient>();
            services.AddSingleton(Dapr.Object);
        });
    }
}
