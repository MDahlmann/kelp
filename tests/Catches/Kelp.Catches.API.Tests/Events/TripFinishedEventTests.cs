using System.Text.Json;
using System.Text.Json.Serialization;
using Kelp.Catches.API.Events;
using Kelp.ServiceDefaults.Dapr;

namespace Kelp.Catches.API.Tests.Events;

public class TripFinishedEventTests
{
    [Fact]
    public void Deserialize_Given_TheGoldenSample_Then_FillsEveryFieldOfCatchesCopy()
    {
        // Arrange
        var golden = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GoldenSamples", "trip-finished.json"));
        // A sample field the copy lacks, or a copy field the sample lacks, fails here instead of going silently missing.
        var strict = new JsonSerializerOptions(KelpJson.SerializerOptions)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true
        };

        // Act
        var tripFinished = JsonSerializer.Deserialize<TripFinishedEvent>(golden, strict);

        // Assert
        Assert.Equal(
            new TripFinishedEvent(
                Guid.Parse("3f2a9c1e-7b4d-4e8a-9c21-5d6e7f8a9b01"),
                Guid.Parse("b7e5d3c1-9a2f-4b6e-8d1c-3e5f7a9b1c2d"),
                new DateTimeOffset(2026, 6, 14, 5, 12, 33, TimeSpan.Zero),
                new DateTimeOffset(2026, 6, 14, 9, 47, 5, TimeSpan.Zero),
                3),
            tripFinished);
    }
}
