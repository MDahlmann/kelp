using System.Net;
using System.Text.Json.Nodes;
using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Tests.Browser;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Client.Tests.Api;

/// <summary>
/// The real <see cref="ITripsApi"/> as the app registers it, so JSON that only fails in the browser fails here too.
/// </summary>
public class TripsApiTests
{
    private readonly RecordingHttpHandler _network = new();

    [Fact]
    public async Task StartTripAsync_Given_SpotNameAndLocation_Then_PostsThemAsCamelCaseJsonAndReturnsTheTripId()
    {
        // Arrange
        _network.ResponseJson = "\"34f83610-0c59-4108-92cd-78aa368c9f9f\"";
        var api = BuildApi();

        // Act
        var tripId = await api.StartTripAsync(
            new StartTripRequest("Old mill weir", new LocationRequest(55.6761, 12.5683)),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f"), tripId);
            Assert.True(JsonNode.DeepEquals(
                JsonNode.Parse("""{"spotName":"Old mill weir","location":{"latitude":55.6761,"longitude":12.5683}}"""),
                JsonNode.Parse(_network.LastRequestBody ?? "null")));
        });
    }

    [Fact]
    public async Task StartTripAsync_Given_Status409WithProblemDetails_Then_ThrowsWithTheServersMessage()
    {
        // Arrange
        _network.ResponseStatus = HttpStatusCode.Conflict;
        _network.ResponseContentType = "application/problem+json";
        _network.ResponseJson = """
            {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.10","title":"Conflict","status":409,"detail":"You already have an active Trip. Finish it before starting a new one."}
            """;
        var api = BuildApi();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ValidationApiException>(() =>
            api.StartTripAsync(new StartTripRequest(null, null), TestContext.Current.CancellationToken));
        Assert.Equal("You already have an active Trip. Finish it before starting a new one.", exception.Content?.Detail);
    }

    [Fact]
    public async Task GetActiveTripsAsync_Given_TheServersList_Then_ReadsEveryActiveTrip()
    {
        // Arrange
        _network.ResponseJson = """
            [{"anglerId":"a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961","tripId":"34f83610-0c59-4108-92cd-78aa368c9f9f","spotName":"Old mill weir","startedAt":"2026-11-30T13:39:21.305138+00:00","catchCount":2},
             {"anglerId":"5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13","tripId":"a6956c08-f39c-47a4-afa7-ba547e8a3657","spotName":null,"startedAt":"2026-11-30T13:39:21.730573+00:00","catchCount":0}]
            """;
        var api = BuildApi();

        // Act
        var activeTrips = await api.GetActiveTripsAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [
                new ActiveTripResponse(Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961"), Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f"),
                    "Old mill weir", new DateTimeOffset(2026, 11, 30, 13, 39, 21, TimeSpan.Zero).AddTicks(3_051_380), 2),
                new ActiveTripResponse(Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"), Guid.Parse("a6956c08-f39c-47a4-afa7-ba547e8a3657"),
                    null, new DateTimeOffset(2026, 11, 30, 13, 39, 21, TimeSpan.Zero).AddTicks(7_305_730), 0),
            ],
            activeTrips);
    }

    [Fact]
    public async Task GetAnglerTripsAsync_Given_AnAnglerId_Then_AsksForThatAnglersTripsAndReadsThem()
    {
        // Arrange
        _network.ResponseJson = """
            [{"id":"34f83610-0c59-4108-92cd-78aa368c9f9f","anglerId":"a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961","spotName":null,"startedAt":"2026-11-30T13:39:21+00:00","finishedAt":null,"catchCount":0},
             {"id":"a6956c08-f39c-47a4-afa7-ba547e8a3657","anglerId":"a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961","spotName":"Old mill weir","startedAt":"2026-11-29T06:00:00+00:00","finishedAt":"2026-11-29T10:30:00+00:00","catchCount":3}]
            """;
        var api = BuildApi();
        var anglerId = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");

        // Act
        var trips = await api.GetAnglerTripsAsync(anglerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("https://kelp.test/api/trips?anglerId=a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961", _network.LastRequest?.RequestUri?.ToString());
            Assert.Equal(
                [
                    new TripResponse(Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f"), anglerId, null,
                        new DateTimeOffset(2026, 11, 30, 13, 39, 21, TimeSpan.Zero), null, 0),
                    new TripResponse(Guid.Parse("a6956c08-f39c-47a4-afa7-ba547e8a3657"), anglerId, "Old mill weir",
                        new DateTimeOffset(2026, 11, 29, 6, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 29, 10, 30, 0, TimeSpan.Zero), 3),
                ],
                trips);
        });
    }

    [Fact]
    public async Task FinishTripAsync_Given_ATripId_Then_PostsToThatTripsFinishRouteWithNoBody()
    {
        // Arrange
        _network.ResponseStatus = HttpStatusCode.NoContent;
        var api = BuildApi();

        // Act
        await api.FinishTripAsync(Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f"), TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(HttpMethod.Post, _network.LastRequest?.Method);
            Assert.Equal("https://kelp.test/api/trips/34f83610-0c59-4108-92cd-78aa368c9f9f/finish", _network.LastRequest?.RequestUri?.ToString());
            Assert.Null(_network.LastRequestBody);
        });
    }

    [Fact]
    public async Task FinishTripAsync_Given_Status409WithProblemDetails_Then_ThrowsWithTheServersMessage()
    {
        // Arrange
        _network.ResponseStatus = HttpStatusCode.Conflict;
        _network.ResponseContentType = "application/problem+json";
        _network.ResponseJson = """
            {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.10","title":"Conflict","status":409,"detail":"This Trip has already been finished."}
            """;
        var api = BuildApi();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ValidationApiException>(() =>
            api.FinishTripAsync(Guid.NewGuid(), TestContext.Current.CancellationToken));
        Assert.Equal("This Trip has already been finished.", exception.Content?.Detail);
    }

    private ITripsApi BuildApi()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SelectedAnglerState(new InMemoryBrowserStorage(), new AnglerDirectory([])));
        services.AddGatewayApi<ITripsApi>(new Uri("https://kelp.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => _network);

        return services.BuildServiceProvider().GetRequiredService<ITripsApi>();
    }
}
