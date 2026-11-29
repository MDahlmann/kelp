using Kelp.ServiceDefaults.Anglers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.ServiceDefaults.Tests.Anglers;

public class AnglerForwardingHandlerTests
{
    private const string ClientName = "downstream";

    [Fact]
    public async Task SendAsync_Given_IncomingAnglerHeader_Then_CopiesItOntoOutgoingCall()
    {
        // Arrange
        var (client, accessor, captured) = BuildClient();
        var incoming = new DefaultHttpContext();
        incoming.Request.Headers[AnglerHeader.Name] = "3f2c9a51-7d4e-4b8a-9c1f-2e6d8b0a4c73";
        accessor.HttpContext = incoming;

        // Act
        await client.GetAsync("http://trips/api/trips/1", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["3f2c9a51-7d4e-4b8a-9c1f-2e6d8b0a4c73"], captured.Request!.Headers.GetValues(AnglerHeader.Name));
    }

    [Fact]
    public async Task SendAsync_Given_NoIncomingRequest_Then_SendsNoAnglerHeader()
    {
        // Arrange
        var (client, _, captured) = BuildClient();

        // Act
        await client.GetAsync("http://trips/api/trips/1", TestContext.Current.CancellationToken);

        // Assert
        Assert.False(captured.Request!.Headers.Contains(AnglerHeader.Name));
    }

    private static (HttpClient Client, IHttpContextAccessor Accessor, CapturingHandler Captured) BuildClient()
    {
        var captured = new CapturingHandler();
        var services = new ServiceCollection();
        services.AddHttpClient(ClientName)
            .AddAnglerForwarding()
            .ConfigurePrimaryHttpMessageHandler(() => captured);

        var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);
        return (client, provider.GetRequiredService<IHttpContextAccessor>(), captured);
    }

    private class CapturingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
