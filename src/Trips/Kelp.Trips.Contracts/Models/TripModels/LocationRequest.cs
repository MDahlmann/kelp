namespace Kelp.Trips.Contracts.Models.TripModels;

/// <summary>Coordinates from the browser's Geolocation API, in decimal degrees.</summary>
public record LocationRequest(double Latitude, double Longitude);
