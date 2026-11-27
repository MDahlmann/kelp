using Kelp.ServiceDefaults.Dapr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;

namespace Kelp.ServiceDefaults.Tests.Dapr;

public class KelpJsonTests
{
    [Fact]
    public async Task AddKelpJson_Given_EndpointReturningEnum_Then_WritesEnumAsString()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddKelpJson();
        await using var app = builder.Build();
        app.MapGet("/kind", () => Results.Ok(new { kind = SampleKind.RainbowTrout }));
        await app.StartAsync(TestContext.Current.CancellationToken);
        using var client = app.GetTestClient();

        // Act
        var body = await client.GetStringAsync("/kind", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("""{"kind":"RainbowTrout"}""", body);
    }

    private enum SampleKind
    {
        Pike,
        RainbowTrout
    }
}
