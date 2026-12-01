using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Tests.Browser;
using Kelp.Feed.Contracts.Models.FeedModels;
using Microsoft.Extensions.DependencyInjection;

namespace Kelp.Client.Tests.Api;

/// <summary>
/// The real <see cref="IFeedApi"/> as the app registers it, so JSON or query strings that only fail in the browser fail
/// here too.
/// </summary>
public class FeedApiTests
{
    private readonly RecordingHttpHandler _network = new();

    [Fact]
    public async Task GetFeedAsync_Given_TheServersPage_Then_ReadsEveryEntryWithItsKind()
    {
        // Arrange
        _network.ResponseJson = """
            [{"id":"1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d","kind":"TripStarted","anglerId":"5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13","occurredAt":"2026-11-30T13:39:21.305138+00:00","tripId":"34f83610-0c59-4108-92cd-78aa368c9f9f","catchId":null,"spotName":"The old pier"}]
            """;
        var api = BuildApi();

        // Act
        var feed = await api.GetFeedAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [
                new FeedEntryResponse(Guid.Parse("1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d"), FeedEntryKind.TripStarted,
                    Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13"), new DateTimeOffset(2026, 11, 30, 13, 39, 21, TimeSpan.Zero).AddTicks(3_051_380),
                    Guid.Parse("34f83610-0c59-4108-92cd-78aa368c9f9f"), null, "The old pier"),
            ],
            feed);
    }

    [Fact]
    public async Task GetFeedAsync_Given_NoBefore_Then_AsksForTheFirstPage()
    {
        // Arrange
        _network.ResponseJson = "[]";
        var api = BuildApi();

        // Act
        await api.GetFeedAsync(take: 20, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal("https://kelp.test/api/feed?take=20", _network.LastRequest?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task GetFeedAsync_Given_BeforeWithFractionalSeconds_Then_SendsItToTheMicrosecondWithItsOffsetEscaped()
    {
        // Arrange
        _network.ResponseJson = "[]";
        var api = BuildApi();
        var before = new DateTimeOffset(2026, 11, 30, 13, 39, 21, TimeSpan.Zero).AddTicks(3_051_380);

        // Act
        await api.GetFeedAsync(before, 20, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            "https://kelp.test/api/feed?before=2026-11-30T13%3A39%3A21.3051380%2B00%3A00&take=20",
            _network.LastRequest?.RequestUri?.AbsoluteUri);
    }

    private IFeedApi BuildApi()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SelectedAnglerState(new InMemoryBrowserStorage(), new AnglerDirectory([])));
        services.AddGatewayApi<IFeedApi>(new Uri("https://kelp.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => _network);

        return services.BuildServiceProvider().GetRequiredService<IFeedApi>();
    }
}
