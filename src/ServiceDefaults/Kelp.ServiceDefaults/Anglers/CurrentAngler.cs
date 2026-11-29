namespace Kelp.ServiceDefaults.Anglers;

internal class CurrentAngler : ICurrentAngler
{
    private Guid? _id;

    public Guid Id => _id ?? throw new InvalidOperationException(
        $"No Angler in this request. A system endpoint can't read {nameof(ICurrentAngler)}.");

    internal void Set(Guid id) => _id = id;
}
