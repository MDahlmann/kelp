using Kelp.Catches.Application.Catches;
using Kelp.Catches.Domain.Catches;
using Kelp.ServiceDefaults.Outbox;

namespace Kelp.Catches.Infrastructure.Catches;

public class CatchRepository : ICatchRepository
{
    private const string CatchLoggedTopic = "catch-logged";

    private readonly CatchesDbContext _db;

    public CatchRepository(CatchesDbContext db)
    {
        _db = db;
    }

    public async Task AddCatchAsync(Catch loggedCatch)
        => await _db.Catches.AddAsync(loggedCatch);

    public void AddToOutbox(CatchLoggedEvent catchLogged)
        => _db.AddToOutbox(CatchLoggedTopic, catchLogged);

    public async Task SaveChangesAsync()
        => await _db.SaveChangesAsync();
}
