using System.Net;
using System.Net.Http.Json;
using Kelp.Catches.Application.KnownTrips;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Infrastructure.KnownTrips;
using Kelp.Catches.Infrastructure.RefitInterfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Refit;

namespace Kelp.Catches.API.Tests.KnownTrips;

/// <summary>
/// The real <see cref="TripsLookup"/> behind <c>POST /api/catches</c>, with Trips' answers faked where the Dapr
/// sidecar would be. Covers the Refit wiring that the mocked lookup in the other tests skips.
/// </summary>
public class TripsLookupTests : IAsyncLifetime
{
    private readonly CatchesApiFixture _fixture;
    private readonly FakeTripsHandler _trips = new();
    private readonly WebApplicationFactory<Program> _factory;

    public TripsLookupTests(CatchesApiFixture fixture)
    {
        _fixture = fixture;
        _factory = fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITripsLookup>();
            services.AddScoped<ITripsLookup, TripsLookup>();
            services.AddHttpClient(UniqueName.ForType<ITripsApi>()).ConfigurePrimaryHttpMessageHandler(() => _trips);
            // A failing Trips is retried once, straight away, so the 503 test doesn't sit through the backoff.
            services.ConfigureAll<HttpStandardResilienceOptions>(options =>
            {
                options.Retry.MaxRetryAttempts = 1;
                options.Retry.Delay = TimeSpan.Zero;
            });
        }));
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _fixture.ResetAsync();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LogCatch_Given_ATripOnlyTripsKnows_Then_AsksTripsThroughDaprWithTheAnglersHeader()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        _trips.Answer = () => TripsAnswers(tripId, anglerId, finishedAt: null);

        // Act
        var response = await LogCatchAsync(anglerId, tripId);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var request = Assert.Single(_trips.Requests);
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.EndsWith($"/v1.0/invoke/trips/method/api/trips/{tripId}", request.Uri.AbsolutePath);
            Assert.Equal([anglerId.ToString()], request.AnglerIds);
        });
    }

    [Fact]
    public async Task LogCatch_Given_TripsAnswersWithAFinishedTrip_Then_ReturnsStatus409()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = Guid.NewGuid();
        _trips.Answer = () => TripsAnswers(tripId, anglerId, finishedAt: "2026-06-14T09:12:00+00:00");

        // Act
        var response = await LogCatchAsync(anglerId, tripId);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task LogCatch_Given_TripsAnswers404_Then_ReturnsStatus404()
    {
        // Arrange
        _trips.Answer = () => new HttpResponseMessage(HttpStatusCode.NotFound);

        // Act
        var response = await LogCatchAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task LogCatch_Given_TripsCannotBeReached_Then_ReturnsStatus503()
    {
        // Arrange
        _trips.Answer = () => new HttpResponseMessage(HttpStatusCode.InternalServerError);

        // Act
        var response = await LogCatchAsync(Guid.NewGuid(), Guid.NewGuid());

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private async Task<HttpResponseMessage> LogCatchAsync(Guid anglerId, Guid tripId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Angler-Id", anglerId.ToString());
        return await client.PostAsJsonAsync("/api/catches", new LogCatchRequest(tripId, "Pike", null, null, null, null, null), Ct);
    }

    // The body of Trips' GET /api/trips/{id}, written out by hand so it doesn't depend on Trips' records.
    private static HttpResponseMessage TripsAnswers(Guid tripId, Guid anglerId, string? finishedAt)
    {
        var finished = finishedAt is null ? "null" : $"\"{finishedAt}\"";
        var json = $$"""
            {"id":"{{tripId}}","anglerId":"{{anglerId}}","spotName":"The deep bend","startedAt":"2026-06-14T05:30:00+00:00","finishedAt":{{finished}}}
            """;
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }
}
