using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Domain.Catches;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Catches.API.Tests.Events;

public class CatchConditionsCapturedEventTests
{
    [Fact]
    public void Serialize_Given_TheGoldenSamplesValues_Then_MatchesTheGoldenSampleExactly()
    {
        // Arrange
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "catch-conditions-captured.json")));
        var captured = new CatchConditionsCapturedEvent(
            Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"),
            new Conditions(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero)));

        // Act
        var serialized = JsonNode.Parse(JsonSerializer.Serialize(captured, KelpJson.SerializerOptions));

        // Assert
        Assert.True(
            JsonNode.DeepEquals(golden, serialized),
            $"Expected {golden?.ToJsonString()} but got {serialized?.ToJsonString()}");
    }
}
