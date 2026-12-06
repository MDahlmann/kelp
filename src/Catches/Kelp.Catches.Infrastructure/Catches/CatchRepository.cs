using Kelp.Catches.Application.Catches;
using Kelp.Catches.Domain.Catches;
using Kelp.ServiceDefaults.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Kelp.Catches.Infrastructure.Catches;

public class CatchRepository : ICatchRepository
{
    private const string CatchLoggedTopic = "catch-logged";
    private const string CatchConditionsCapturedTopic = "catch-conditions-captured";

    private readonly CatchesDbContext _db;

    public CatchRepository(CatchesDbContext db)
    {
        _db = db;
    }

    public async Task AddCatchAsync(Catch loggedCatch)
        => await _db.Catches.AddAsync(loggedCatch);

    public async Task<Catch?> GetByIdAsync(Guid catchId)
        => await _db.Catches.SingleOrDefaultAsync(c => c.Id == catchId);

    public void AddToOutbox(CatchLoggedEvent catchLogged)
        => _db.AddToOutbox(CatchLoggedTopic, catchLogged);

    public void AddToOutbox(CatchConditionsCapturedEvent catchConditionsCaptured)
        => _db.AddToOutbox(CatchConditionsCapturedTopic, catchConditionsCaptured);

    public async Task SaveChangesAsync()
        => await _db.SaveChangesAsync();
}
