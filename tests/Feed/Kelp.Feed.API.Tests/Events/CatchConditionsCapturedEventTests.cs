using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Feed.API.Events;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Feed.API.Tests.Events;

public class CatchConditionsCapturedEventTests
{
    [Fact]
    public void Deserialize_Given_TheGoldenSample_Then_FillsEveryFieldOfFeedsCopy()
    {
        // Arrange
        var golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "catch-conditions-captured.json"));
        // A sample field the copy lacks, or a copy field the sample lacks, fails here instead of going silently missing.
        var strict = new JsonSerializerOptions(KelpJson.SerializerOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true
        };

        // Act
        var captured = JsonSerializer.Deserialize<CatchConditionsCapturedEvent>(golden, strict);

        // Assert
        Assert.Equal(
            new CatchConditionsCapturedEvent(
                Guid.Parse("8c4e2b7a-1d3f-4a5b-8e9c-0f1a2b3c4d5e"),
                new CapturedConditions(12.8, 3.6, 240, 61, new DateTimeOffset(2026, 6, 14, 6, 0, 0, TimeSpan.Zero))),
            captured);
    }
}
