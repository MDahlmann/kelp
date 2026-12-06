using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.ServiceDefaults.Dapr;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Domain.Trips;

namespace Kelp.Trips.API.Tests.Events;

public class TripConditionsCapturedEventTests
{
    [Fact]
    public void Serialize_Given_TheGoldenSamplesValues_Then_MatchesTheGoldenSampleExactly()
    {
        // Arrange
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "trip-conditions-captured.json")));
        var captured = new TripConditionsCapturedEvent(
            Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
            new Conditions(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero)));

        // Act
        var serialized = JsonNode.Parse(JsonSerializer.Serialize(captured, KelpJson.SerializerOptions));

        // Assert
        Assert.True(
            JsonNode.DeepEquals(golden, serialized),
            $"Expected {golden?.ToJsonString()} but got {serialized?.ToJsonString()}");
    }
}
