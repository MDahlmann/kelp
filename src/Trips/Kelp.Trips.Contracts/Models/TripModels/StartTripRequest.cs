namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>Starts a Trip. Both fields are optional: the Angler may name no Spot and the browser may give no location.</summary>
public record StartTripRequest(string? SpotName, LocationRequest? Location);
