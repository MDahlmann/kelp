using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Trips.Contracts.Models.TripModels;

namespace Kelp.Client.RefitInterfaces;

/// <summary>
/// The client's own copy of the Bff's Trip Detail response (ADR 0003): a Trip with its Catches. When Catches couldn't
/// answer, <see cref="CatchesUnavailable"/> is <c>true</c> and <see cref="Catches"/> is empty.
/// </summary>
public record TripDetailResponse(TripResponse Trip, List<CatchResponse> Catches, bool CatchesUnavailable);
