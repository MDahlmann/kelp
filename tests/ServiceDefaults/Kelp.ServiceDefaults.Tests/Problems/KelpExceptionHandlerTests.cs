using System.Net;
using System.Net.Http.Json;
using Kelp.ServiceDefaults.Problems;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kelp.ServiceDefaults.Tests.Problems;

public class KelpExceptionHandlerTests : IAsyncLifetime
{
    private const string SecretMessage = "connection string Password=hunter2";

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        _app = await StartAppAsync(Environments.Production);
        _client = _app.GetTestClient();
    }

    private static async Task<WebApplication> StartAppAsync(string environmentName, Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environmentName });
        builder.WebHost.UseTestServer();
        configureServices?.Invoke(builder.Services);
        builder.Services.AddKelpProblemDetails(map => map
            .Add<TestConflictException>(409)
            .Add<TestBadRequestException>(400));

        var app = builder.Build();
        app.UseExceptionHandler();
        app.MapGet("/not-found", () => { throw new KeyNotFoundException("Trip not found."); });
        app.MapGet("/conflict", () => { throw new TestConflictException("Angler already has an active Trip."); });
        app.MapGet("/derived", () => { throw new TestDerivedBadRequestException("Spot name is too long."); });
        app.MapGet("/unmapped", () => { throw new InvalidOperationException(SecretMessage); });

        await app.StartAsync();
        return app;
    }

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task Handle_Given_KeyNotFoundException_Then_ReturnsStatus404()
    {
        // Act
        var response = await _client.GetAsync("/not-found", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Handle_Given_RegisteredException_Then_ReturnsItsStatusWithMessage()
    {
        // Act
        var response = await _client.GetAsync("/conflict", TestContext.Current.CancellationToken);

        // Assert
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(TestContext.Current.CancellationToken);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal("Angler already has an active Trip.", problem?.Detail);
        });
    }

    [Fact]
    public async Task Handle_Given_SubclassOfRegisteredException_Then_ReturnsTheBaseTypesStatus()
    {
        // Act
        var response = await _client.GetAsync("/derived", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Handle_Given_UnmappedException_Then_ReturnsStatus500WithoutMessage(string environmentName)
    {
        // Arrange
        await using var app = await StartAppAsync(environmentName);
        using var client = app.GetTestClient();

        // Act
        var response = await client.GetAsync("/unmapped", TestContext.Current.CancellationToken);

        // Assert
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.DoesNotContain("hunter2", body);
            Assert.DoesNotContain(nameof(InvalidOperationException), body);
        });
    }

    [Fact]
    public async Task Handle_Given_UnmappedExceptionAndHookCopyingExceptionMessage_Then_ReturnsStatus500WithoutMessage()
    {
        // Arrange
        await using var app = await StartAppAsync(Environments.Production, services =>
            services.Configure<ProblemDetailsOptions>(options =>
                options.CustomizeProblemDetails = context => context.ProblemDetails.Detail ??= context.Exception?.Message));
        using var client = app.GetTestClient();

        // Act
        var response = await client.GetAsync("/unmapped", TestContext.Current.CancellationToken);

        // Assert
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.DoesNotContain("hunter2", body);
        });
    }

    private class TestConflictException(string message) : Exception(message);

    private class TestBadRequestException(string message) : Exception(message);

    private class TestDerivedBadRequestException(string message) : TestBadRequestException(message);
}
