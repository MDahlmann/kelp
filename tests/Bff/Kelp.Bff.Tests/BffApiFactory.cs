using Kelp.Bff.RefitInterfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Kelp.Bff.Tests;

/// <summary>
/// Runs the Bff without a sidecar. Trips and Catches are the <see cref="TripsApi"/> and <see cref="CatchesApi"/>
/// mocks, which answer nothing until a test sets them up.
/// </summary>
public class BffApiFactory : WebApplicationFactory<Program>
{
    public Mock<ITripsApi> TripsApi { get; } = new();
    public Mock<ICatchesApi> CatchesApi { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITripsApi>();
            services.AddSingleton(TripsApi.Object);
            services.RemoveAll<ICatchesApi>();
            services.AddSingleton(CatchesApi.Object);
        });
    }
}
