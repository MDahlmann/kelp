using System.Net;
using System.Text.Json.Nodes;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Client.Anglers;
using Kelp.Client.RefitInterfaces;
using Kelp.Client.Tests.Browser;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Kelp.Client.Tests.Api;

/// <summary>
/// The real <see cref="ICatchesApi"/> as the app registers it, so JSON that only fails in the browser fails here too.
/// </summary>
public class CatchesApiTests
{
    private readonly RecordingHttpHandler _network = new();

    [Fact]
    public async Task LogCatchAsync_Given_EveryField_Then_PostsThemAsCamelCaseJsonAndReturnsTheCatchId()
    {
        // Arrange
        _network.ResponseJson = "\"8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e\"";
        var api = BuildApi();

        // Act
        var catchId = await api.LogCatchAsync(
            new LogCatchRequest(Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"), "RainbowTrout", 54.5m, 1.85m,
                "The deep bend", "Took a green streamer", new LocationRequest(55.6761, 12.5683)),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal(Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"), catchId);
            Assert.Equal("https://kelp.test/api/catches", _network.LastRequest?.RequestUri?.AbsoluteUri);
            Assert.True(JsonNode.DeepEquals(
                JsonNode.Parse("""
                    {"tripId":"3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01","species":"RainbowTrout","lengthCm":54.5,"weightKg":1.85,
                     "spotName":"The deep bend","note":"Took a green streamer","location":{"latitude":55.6761,"longitude":12.5683}}
                    """),
                JsonNode.Parse(_network.LastRequestBody ?? "null")));
        });
    }

    [Fact]
    public async Task LogCatchAsync_Given_Status403WithProblemDetails_Then_ThrowsWithTheServersMessage()
    {
        // Arrange
        _network.ResponseStatus = HttpStatusCode.Forbidden;
        _network.ResponseContentType = "application/problem+json";
        _network.ResponseJson = """
            {"title":"Forbidden","status":403,"detail":"You can only log Catches on your own Trip."}
            """;
        var api = BuildApi();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ValidationApiException>(() =>
            api.LogCatchAsync(new LogCatchRequest(Guid.NewGuid(), "Pike", null, null, null, null, null), TestContext.Current.CancellationToken));
        Assert.Equal("You can only log Catches on your own Trip.", exception.Content?.Detail);
    }

    [Fact]
    public async Task GetSpeciesAsync_Given_TheServersList_Then_ReadsCodesAndDisplayNames()
    {
        // Arrange
        _network.ResponseJson = """[{"code":"Pike","displayName":"Pike"},{"code":"RainbowTrout","displayName":"Rainbow trout"}]""";
        var api = BuildApi();

        // Act
        var species = await api.GetSpeciesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.Equal("https://kelp.test/api/species", _network.LastRequest?.RequestUri?.AbsoluteUri);
            Assert.Equal([new SpeciesResponse("Pike", "Pike"), new SpeciesResponse("RainbowTrout", "Rainbow trout")], species);
        });
    }

    private ICatchesApi BuildApi()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SelectedAnglerState(new InMemoryBrowserStorage(), new AnglerDirectory([])));
        services.AddGatewayApi<ICatchesApi>(new Uri("https://kelp.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => _network);

        return services.BuildServiceProvider().GetRequiredService<ICatchesApi>();
    }
}
