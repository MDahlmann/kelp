using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Kelp.Trips.Infrastructure.RefitInterfaces;
using Kelp.Trips.Infrastructure.Trips;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Refit;

namespace Kelp.Trips.API.Tests.Trips;

/// <summary>
/// The real <see cref="ConditionsLookup"/> behind the <c>trip-started</c> subscription, with Conditions' answers faked
/// where the Dapr sidecar would be. Covers the Refit wiring that the mocked lookup in the other tests skips.
/// </summary>
public class ConditionsLookupTests : IAsyncLifetime
{
    private readonly TripsApiFixture _fixture;
    private readonly FakeConditionsHandler _conditions = new();
    private readonly WebApplicationFactory<Program> _factory;

    public ConditionsLookupTests(TripsApiFixture fixture)
    {
        _fixture = fixture;
        _factory = fixture.Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IConditionsLookup>();
            services.AddScoped<IConditionsLookup, ConditionsLookup>();
            services.AddHttpClient(UniqueName.ForType<IConditionsApi>()).ConfigurePrimaryHttpMessageHandler(() => _conditions);
            // A failing Conditions is retried once, straight away, so the RETRY test doesn't sit through the backoff.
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
    public async Task TripStarted_Given_ATripWithAStartLocation_Then_AsksConditionsThroughDaprForItsPlaceAndStartTime()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(anglerId);
        _conditions.Answer = ConditionsAnswers;

        // Act
        await DeliverTripStartedAsync(tripId, anglerId);

        // Assert
        var request = Assert.Single(_conditions.Requests);
        var query = HttpUtility.ParseQueryString(request.Query);
        Assert.Multiple(() =>
        {
            Assert.EndsWith("/v1.0/invoke/conditions/method/api/conditions", request.AbsolutePath);
            Assert.Equal("55.6761", query["latitude"]);
            Assert.Equal("12.5683", query["longitude"]);
            Assert.Equal(TripsApiFactory.ServerNow, DateTimeOffset.Parse(query["recordedAt"]!));
        });
    }

    [Fact]
    public async Task TripStarted_Given_ConditionsAnswers_Then_GetTripIncludesItsAnswer()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(anglerId);
        _conditions.Answer = ConditionsAnswers;

        // Act
        await DeliverTripStartedAsync(tripId, anglerId);

        // Assert
        var trip = await AnglerClient(anglerId).GetFromJsonAsync<TripResponse>($"/api/trips/{tripId}", Ct);
        Assert.Equal(new ConditionsResponse(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)), trip?.Conditions);
    }

    [Fact]
    public async Task TripStarted_Given_ConditionsAnswers503_Then_AnswersRetry()
    {
        // Arrange
        var anglerId = Guid.NewGuid();
        var tripId = await StartTripAsync(anglerId);
        _conditions.Answer = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        // Act
        var response = await DeliverTripStartedAsync(tripId, anglerId);

        // Assert
        var status = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
        Assert.Equal("RETRY", status);
    }

    private HttpClient AnglerClient(Guid anglerId)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Angler-Id", anglerId.ToString());
        return client;
    }

    private async Task<Guid> StartTripAsync(Guid anglerId)
    {
        var response = await AnglerClient(anglerId).PostAsJsonAsync("/api/trips", new StartTripRequest(null, new LocationRequest(55.6761, 12.5683)), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private async Task<HttpResponseMessage> DeliverTripStartedAsync(Guid tripId, Guid anglerId)
        => await _factory.CreateClient().PostAsync("/subscriptions/trip-started", CloudEvents.TripStarted(tripId, anglerId, TripsApiFactory.ServerNow), Ct);

    // The body of Conditions' GET /api/conditions, written out by hand so it doesn't depend on Conditions' records.
    private static HttpResponseMessage ConditionsAnswers()
    {
        const string json = """
            {"temperatureC":11.4,"windSpeedMs":4.2,"windDirectionDeg":225,"weatherCode":3,"observedAt":"2026-06-14T05:00:00+00:00"}
            """;
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }
}
