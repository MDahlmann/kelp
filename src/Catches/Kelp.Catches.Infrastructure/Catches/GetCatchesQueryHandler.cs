using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Domain.Catches;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Catches.Infrastructure.Catches;

public class GetCatchesQueryHandler : IQueryHandler<GetCatchesQuery, List<CatchResponse>>
{
    private readonly CatchesDbContext _db;

    public GetCatchesQueryHandler(CatchesDbContext db)
    {
        _db = db;
    }

    public async Task<List<CatchResponse>> HandleAsync(GetCatchesQuery query)
        => await _db.Catches
            .AsNoTracking()
            .Where(c => c.TripId == query.TripId)
            .OrderBy(c => c.LoggedAt)
            .ThenBy(c => c.Id)
            .Select(c => new CatchResponse(
                c.Id,
                c.TripId,
                c.AnglerId,
                SpeciesCatalog.CodeOf(c.Species),
                c.LengthCm,
                c.WeightKg,
                c.SpotName,
                c.Note,
                c.LoggedAt,
                c.Conditions == null
                    ? null
                    : new ConditionsResponse(
                        c.Conditions.TemperatureC,
                        c.Conditions.WindSpeedMs,
                        c.Conditions.WindDirectionDeg,
                        c.Conditions.WeatherCode,
                        c.Conditions.ObservedAt)))
            .ToListAsync();
}
