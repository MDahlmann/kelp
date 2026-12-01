using System.Text.Json;
using System.Text.Json.Nodes;
using Kelp.Catches.Application.Catches;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Catches.API.Tests.Events;

public class CatchLoggedEventTests
{
    [Fact]
    public void Serialize_Given_TheGoldenSamplesValues_Then_MatchesTheGoldenSampleExactly()
    {
        // Arrange
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "catch-logged.json")));
        var catchLogged = new CatchLoggedEvent(
            Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"),
            Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
            Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d"),
            "RainbowTrout",
            54.5m,
            1.85m,
            "The deep bend",
            new DateTimeOffset(2026, 6, 14, 6, 41, 18, TimeSpan.Zero));

        // Act
        var serialized = JsonNode.Parse(JsonSerializer.Serialize(catchLogged, KelpJson.SerializerOptions));

        // Assert
        Assert.True(
            JsonNode.DeepEquals(golden, serialized),
            $"Expected {golden?.ToJsonString()} but got {serialized?.ToJsonString()}");
    }
}
