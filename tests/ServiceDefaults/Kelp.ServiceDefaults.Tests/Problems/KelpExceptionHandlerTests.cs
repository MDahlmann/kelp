using System.Net;
using System.Net.Http.Json;
using Kelp.ServiceDefaults.Problems;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;

namespace Kelp.ServiceDefaults.Tests.Problems;

public class KelpExceptionHandlerTests : IAsyncLifetime
{
    private const string SecretMessage = "connection string Password=hunter2";

    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddKelpProblemDetails(map => map
            .Add<TestConflictException>(409)
            .Add<TestBadRequestException>(400));

        _app = builder.Build();
        _app.UseExceptionHandler();
        _app.MapGet("/not-found", () => { throw new KeyNotFoundException("Trip not found."); });
        _app.MapGet("/conflict", () => { throw new TestConflictException("Angler already has an active Trip."); });
        _app.MapGet("/derived", () => { throw new TestDerivedBadRequestException("Spot name is too long."); });
        _app.MapGet("/unmapped", () => { throw new InvalidOperationException(SecretMessage); });

        await _app.StartAsync();
        _client = _app.GetTestClient();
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

    [Fact]
    public async Task Handle_Given_UnmappedException_Then_ReturnsStatus500WithoutMessage()
    {
        // Act
        var response = await _client.GetAsync("/unmapped", TestContext.Current.CancellationToken);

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
