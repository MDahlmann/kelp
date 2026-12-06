using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Infrastructure.Catches;
using Kelp.Catches.Infrastructure.RefitInterfaces;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Refit;

namespace Kelp.Catches.API.Tests.Catches;

/// <summary>
/// The real <see cref="ConditionsLookup"/> behind the <c>catch-logged</c> subscription, with Conditions' answers faked
/// where the Dapr sidecar would be. Covers the Refit wiring that the mocked lookup in the other tests skips.
/// </summary>
public class ConditionsLookupTests : IAsyncLifetime
{
    private static readonly Guid TripId = Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01");
    private static readonly Guid AnglerId = Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d");

    private readonly CatchesApiFixture _fixture;
    private readonly FakeConditionsHandler _conditions = new();
    private readonly WebApplicationFactory<Program> _factory;

    public ConditionsLookupTests(CatchesApiFixture fixture)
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
    public async Task CatchLogged_Given_ACatchWithALocation_Then_AsksConditionsThroughDaprForItsPlaceAndLoggedAt()
    {
        // Arrange
        var catchId = await LogCatchAsync();
        _conditions.Answer = ConditionsAnswers;

        // Act
        await DeliverCatchLoggedAsync(catchId);

        // Assert
        var request = Assert.Single(_conditions.Requests);
        var query = HttpUtility.ParseQueryString(request.Query);
        Assert.Multiple(() =>
        {
            Assert.EndsWith("/v1.0/invoke/conditions/method/api/conditions", request.AbsolutePath);
            Assert.Equal("55.6761", query["latitude"]);
            Assert.Equal("12.5683", query["longitude"]);
            Assert.Equal(CatchesApiFactory.ServerNow, DateTimeOffset.Parse(query["recordedAt"]!));
        });
    }

    [Fact]
    public async Task CatchLogged_Given_ConditionsAnswers_Then_GetCatchesIncludesItsAnswer()
    {
        // Arrange
        var catchId = await LogCatchAsync();
        _conditions.Answer = ConditionsAnswers;

        // Act
        await DeliverCatchLoggedAsync(catchId);

        // Assert
        var catches = await AnglerClient().GetFromJsonAsync<List<CatchResponse>>($"/api/catches?tripId={TripId}", Ct);
        Assert.Equal(
            new ConditionsResponse(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero)),
            Assert.Single(catches!).Conditions);
    }

    [Fact]
    public async Task CatchLogged_Given_ConditionsAnswers503_Then_AnswersRetry()
    {
        // Arrange
        var catchId = await LogCatchAsync();
        _conditions.Answer = () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        // Act
        var response = await DeliverCatchLoggedAsync(catchId);

        // Assert
        var status = (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("status").GetString();
        Assert.Equal("RETRY", status);
    }

    private HttpClient AnglerClient()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Angler-Id", AnglerId.ToString());
        return client;
    }

    private async Task<Guid> LogCatchAsync()
    {
        await _factory.CreateClient().DeliverTripStartedAsync(TripId, AnglerId);
        var response = await AnglerClient().PostAsJsonAsync("/api/catches",
            new LogCatchRequest(TripId, "Pike", null, null, null, null, new LocationRequest(55.6761, 12.5683)), Ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Guid>(Ct);
    }

    private async Task<HttpResponseMessage> DeliverCatchLoggedAsync(Guid catchId)
        => await _factory.CreateClient().PostAsync("/subscriptions/catch-logged",
            CloudEvents.CatchLogged(catchId, TripId, AnglerId, CatchesApiFactory.ServerNow), Ct);

    // The body of Conditions' GET /api/conditions, written out by hand so it doesn't depend on Conditions' records.
    private static HttpResponseMessage ConditionsAnswers()
    {
        const string json = """
            {"temperatureC":12.8,"windSpeedMs":3.6,"windDirectionDeg":240,"weatherCode":61,"observedAt":"2026-06-14T06:00:00+00:00"}
            """;
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }
}
