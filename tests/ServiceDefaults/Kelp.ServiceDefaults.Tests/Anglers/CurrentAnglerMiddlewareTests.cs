using System.Net;
using Dapr;
using Kelp.ServiceDefaults.Anglers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.ServiceDefaults.Tests.Anglers;

public class CurrentAnglerMiddlewareTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddCurrentAngler();

        _app = builder.Build();
        _app.UseCurrentAngler();
        _app.MapGet("/api/me", (ICurrentAngler angler) => Results.Ok(angler.Id));
        _app.MapGet("/api/lookup", () => Results.Ok("system")).AsSystemEndpoint();
        _app.MapPost("/subscriptions/something", () => Results.Ok(new { status = "SUCCESS" }))
            .WithTopic("pubsub", "something");

        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task Request_Given_NoAnglerHeader_Then_ReturnsStatus401()
    {
        // Act
        var response = await _client.GetAsync("/api/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Request_Given_MalformedAnglerHeader_Then_ReturnsStatus401(string headerValue)
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.TryAddWithoutValidation(AnglerHeader.Name, headerValue);

        // Act
        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_Given_ValidAnglerHeader_Then_ExposesAnglerThroughCurrentAngler()
    {
        // Arrange
        var anglerId = Guid.Parse("3f2c9a51-7d4e-4b8a-9c1f-2e6d8b0a4c73");
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Add(AnglerHeader.Name, anglerId.ToString());

        // Act
        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal($"\"{anglerId}\"", body);
        });
    }

    [Fact]
    public async Task Request_Given_SystemEndpointWithoutAnglerHeader_Then_ReturnsStatus200()
    {
        // Act
        var response = await _client.GetAsync("/api/lookup", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Request_Given_UnknownRouteWithValidAnglerHeader_Then_ReturnsStatus404()
    {
        // Arrange
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/nowhere");
        request.Headers.Add(AnglerHeader.Name, "3f2c9a51-7d4e-4b8a-9c1f-2e6d8b0a4c73");

        // Act
        var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Request_Given_RoutingAddedAfterMiddlewareAndNoAnglerHeader_Then_ReturnsStatus401()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddCurrentAngler();
        await using var app = builder.Build();
        app.UseCurrentAngler();
        app.UseRouting();
        app.MapGet("/api/me", (ICurrentAngler angler) => Results.Ok(angler.Id));
        await app.StartAsync(TestContext.Current.CancellationToken);
        using var client = app.GetTestClient();

        // Act
        var response = await client.GetAsync("/api/me", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_Given_SubscriptionEndpointWithoutAnglerHeader_Then_ReturnsStatus200()
    {
        // Act
        var response = await _client.PostAsync("/subscriptions/something", null, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
