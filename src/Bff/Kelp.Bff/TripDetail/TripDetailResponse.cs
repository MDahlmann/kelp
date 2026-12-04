using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Bff.TripDetail;

/// <summary>
/// A Trip with its Catches, as <c>GET /api/views/trip-detail/{tripId}</c> returns it. When Catches couldn't answer,
/// <see cref="CatchesUnavailable"/> is <c>true</c> and <see cref="Catches"/> is empty.
/// </summary>
public record TripDetailResponse(TripResponse Trip, List<CatchResponse> Catches, bool CatchesUnavailable);
