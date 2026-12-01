using Kelp.Trips.Application;
using Kelp.Trips.Application.Trips;
using Kelp.Trips.Contracts.Models.TripModels;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Trips.Infrastructure.Trips;

public class GetActiveTripsQueryHandler : IQueryHandler<GetActiveTripsQuery, List<ActiveTripResponse>>
{
    private readonly TripsDbContext _db;

    public GetActiveTripsQueryHandler(TripsDbContext db)
    {
        _db = db;
    }

    public async Task<List<ActiveTripResponse>> HandleAsync(GetActiveTripsQuery query)
        => await _db.Trips
            .AsNoTracking()
            .Where(t => t.FinishedAt == null)
            .OrderBy(t => t.StartedAt)
            .Select(t => new ActiveTripResponse(t.AnglerId, t.Id, t.SpotName, t.StartedAt, t.CountedCatches.Count()))
            .ToListAsync();
}
