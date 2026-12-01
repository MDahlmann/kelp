using System.Net;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Tests.Browser;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Client.Tests.Api;

/// <summary>
/// The real <see cref="IViewsApi"/> as the app registers it, so JSON that only fails in the browser fails here too.
/// </summary>
public class ViewsApiTests
{
    private static readonly Guid AnglerId = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid TripId = Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f");

    private readonly RecordingHttpHandler _network = new();

    [Fact]
    public async Task GetTripDetailAsync_Given_TheBffsAnswer_Then_AsksForTheTripAndReadsItWithItsCatches()
    {
        // Arrange
        _network.ResponseJson = $$"""
            {"trip":{"id":"{{TripId}}","anglerId":"{{AnglerId}}","spotName":"Old mill weir","startedAt":"2026-06-14T05:12:33+00:00","finishedAt":"2026-06-14T09:30:00+00:00","catchCount":1},
             "catches":[{"id":"8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e","tripId":"{{TripId}}","anglerId":"{{AnglerId}}","species":"Pike","lengthCm":54.5,"weightKg":1.85,"spotName":"Reed bed","note":"On a spinner","loggedAt":"2026-06-14T06:41:18+00:00"}],
             "catchesUnavailable":false}
            """;
        var api = BuildApi();

        // Act
        var detail = await api.GetTripDetailAsync(TripId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal($"https://kelp.test/api/views/trip-detail/{TripId}", _network.LastRequest?.RequestUri?.ToString());
            Assert.Equal(new TripResponse(TripId, AnglerId, "Old mill weir", new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero),
                new DateTimeOffset(2026, 6, 14, 9, 30, 0, TimeSpan.Zero), 1), detail.Trip);
            Assert.Equal([new CatchResponse(Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"), TripId, AnglerId, "Pike", 54.5m, 1.85m,
                "Reed bed", "On a spinner", new DateTimeOffset(2026, 6, 14, 6, 41, 18, TimeSpan.Zero))], detail.Catches);
            Assert.False(detail.CatchesUnavailable);
        });
    }

    [Fact]
    public async Task GetTripDetailAsync_Given_CatchesUnavailable_Then_ReadsTheFlag()
    {
        // Arrange
        _network.ResponseJson = $$"""
            {"trip":{"id":"{{TripId}}","anglerId":"{{AnglerId}}","spotName":null,"startedAt":"2026-06-14T05:12:33+00:00","finishedAt":null,"catchCount":0},
             "catches":[],"catchesUnavailable":true}
            """;
        var api = BuildApi();

        // Act
        var detail = await api.GetTripDetailAsync(TripId, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(detail.CatchesUnavailable);
    }

    [Fact]
    public async Task GetTripDetailAsync_Given_Status404_Then_ThrowsWithTheStatus()
    {
        // Arrange
        _network.ResponseStatus = HttpStatusCode.NotFound;
        _network.ResponseContentType = "application/problem+json";
        _network.ResponseJson = """{"title":"Not Found","status":404,"detail":"The Trip doesn't exist."}""";
        var api = BuildApi();

        // Act & Assert
        var exception = await Assert.ThrowsAnyAsync<ApiException>(() =>
            api.GetTripDetailAsync(TripId, TestContext.Current.CancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, exception.StatusCode);
    }

    private IViewsApi BuildApi()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SelectedAnglerState(new InMemoryBrowserStorage(), new AnglerDirectory([])));
        services.AddGatewayApi<IViewsApi>(new Uri("https://kelp.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => _network);

        return services.BuildServiceProvider().GetRequiredService<IViewsApi>();
    }
}
