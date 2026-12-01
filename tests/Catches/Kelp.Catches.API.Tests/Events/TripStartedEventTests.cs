using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Catches.API.Events;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Catches.API.Tests.Events;

public class TripStartedEventTests
{
    [Fact]
    public void Deserialize_Given_TheGoldenSample_Then_FillsEveryFieldOfCatchesCopy()
    {
        // Arrange
        var golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "trip-started.json"));
        // A sample field the copy lacks, or a copy field the sample lacks, fails here instead of going silently missing.
        var strict = new JsonSerializerOptions(KelpJson.SerializerOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true
        };

        // Act
        var tripStarted = JsonSerializer.Deserialize<TripStartedEvent>(golden, strict);

        // Assert
        Assert.Equal(
            new TripStartedEvent(
                Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
                Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d"),
                "Old mill weir",
                new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero)),
            tripStarted);
    }
}
