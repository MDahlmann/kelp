using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Feed.API.Events;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Feed.API.Tests.Events;

public class TripConditionsCapturedEventTests
{
    [Fact]
    public void Deserialize_Given_TheGoldenSample_Then_FillsEveryFieldOfFeedsCopy()
    {
        // Arrange
        var golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "trip-conditions-captured.json"));
        // A sample field the copy lacks, or a copy field the sample lacks, fails here instead of going silently missing.
        var strict = new JsonSerializerOptions(KelpJson.SerializerOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true
        };

        // Act
        var captured = JsonSerializer.Deserialize<TripConditionsCapturedEvent>(golden, strict);

        // Assert
        Assert.Equal(
            new TripConditionsCapturedEvent(
                Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
                new CapturedConditions(11.4, 4.2, 225, 3, new DateTimeOffset(2026, 6, 14, 5, 0, 0, TimeSpan.Zero))),
            captured);
    }
}
