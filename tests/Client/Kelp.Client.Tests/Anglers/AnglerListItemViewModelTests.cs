using Kelp.Client.Anglers;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.Tests.Anglers;

public class AnglerListItemViewModelTests
{
    private static readonly Guid Mikkel = Guid.Parse("a3c1e8f0-6b2d-4e57-9f1a-0d84c2b7e961");
    private static readonly Guid Jonas = Guid.Parse("5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13");
    private static readonly Guid Sofie = Guid.Parse("c7d2e9a1-3f4b-4c5d-8e6f-1a2b3c4d5e6f");
    private static readonly AnglerDirectory Anglers = new(
    [
        new AnglerViewModel(Mikkel, "Mikkel"),
        new AnglerViewModel(Jonas, "Jonas"),
        new AnglerViewModel(Sofie, "Sofie")
    ]);
    private static readonly DateTimeOffset StartedAt = new(2026, 6, 14, 5, 12, 33, TimeSpan.Zero);

    [Fact]
    public void ListOthers_Given_TheSelectedAngler_Then_ListsEveryOtherAnglerInDirectoryOrder()
    {
        // Act
        var others = AnglerListItemViewModel.ListOthers(Anglers, Mikkel, []);

        // Assert
        Assert.Equal(
            [
                new AnglerListItemViewModel(Jonas, "Jonas", "anglers/5b1f0c2e-8d3a-4f6b-9a71-2e4c6d8f0a13", false),
                new AnglerListItemViewModel(Sofie, "Sofie", "anglers/c7d2e9a1-3f4b-4c5d-8e6f-1a2b3c4d5e6f", false)
            ],
            others);
    }

    [Fact]
    public void ListOthers_Given_ActiveTrips_Then_MarksOnlyTheAnglersWhoHaveOne()
    {
        // Arrange
        List<ActiveTripResponse> activeTrips =
        [
            new(Mikkel, Guid.NewGuid(), null, StartedAt, 0),
            new(Sofie, Guid.NewGuid(), "Old mill weir", StartedAt, 1)
        ];

        // Act
        var others = AnglerListItemViewModel.ListOthers(Anglers, Mikkel, activeTrips);

        // Assert
        Assert.Equal([(Jonas, false), (Sofie, true)], others.Select(a => (a.AnglerId, a.IsOnATrip)));
    }
}
