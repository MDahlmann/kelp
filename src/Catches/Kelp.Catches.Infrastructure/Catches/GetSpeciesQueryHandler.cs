using Kelp.Catches.Application;
using Kelp.Catches.Application.Catches;
using Kelp.Catches.Contracts.Models.CatchModels;
using Kelp.Catches.Domain.Catches;

namespace Kelp.Catches.Infrastructure.Catches;

/// <summary>Answers from the Domain's fixed Species list. It isn't stored, so there is no database read.</summary>
public class GetSpeciesQueryHandler : IQueryHandler<GetSpeciesQuery, List<SpeciesResponse>>
{
    public Task<List<SpeciesResponse>> HandleAsync(GetSpeciesQuery query)
        => Task.FromResult(SpeciesCatalog.All
            .Select(s => new SpeciesResponse(SpeciesCatalog.CodeOf(s), SpeciesCatalog.DisplayNameOf(s)))
            .ToList());
}
