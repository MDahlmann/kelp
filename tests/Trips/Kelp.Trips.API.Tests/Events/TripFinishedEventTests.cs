using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.ServiceDefaults.Dapr;
using Kelp.Trips.Application.Trips;

namespace Kelp.Trips.API.Tests.Events;

public class TripFinishedEventTests
{
    [Fact]
    public void Serialize_Given_TheGoldenSamplesValues_Then_MatchesTheGoldenSampleExactly()
    {
        // Arrange
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "trip-finished.json")));
        var tripFinished = new TripFinishedEvent(
            Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
            Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d"),
            new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero),
            new DateTimeOffset(2026, 6, 14, 9, 47, 5, TimeSpan.Zero),
            3);

        // Act
        var serialized = JsonNode.Parse(JsonSerializer.Serialize(tripFinished, KelpJson.SerializerOptions));

        // Assert
        Assert.True(
            JsonNode.DeepEquals(golden, serialized),
            $"Expected {golden?.ToJsonString()} but got {serialized?.ToJsonString()}");
    }
}
