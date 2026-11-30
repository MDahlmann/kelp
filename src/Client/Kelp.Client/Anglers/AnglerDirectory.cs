using System.Text.Json;

namespace Kelp.Client.Anglers;

/// <summary>
/// The fixed list of Anglers from <c>anglers.json</c>. No backend owns Angler data (ADR 0001), so every display name
/// is looked up here by Angler id.
/// </summary>
public class AnglerDirectory
{
    // Services don't check Angler ids against the list (ADR 0001), so an id may be missing from it.
    public const string UnknownAnglerName = "Unknown Angler";

    private readonly IReadOnlyList<AnglerViewModel> _anglers;

    public AnglerDirectory(IReadOnlyList<AnglerViewModel> anglers)
    {
        _anglers = anglers;
    }

    public IReadOnlyList<AnglerViewModel> All => _anglers;

    public static AnglerDirectory FromJson(string json)
        => new(JsonSerializer.Deserialize<List<AnglerViewModel>>(json, JsonSerializerOptions.Web) ?? []);

    public AnglerViewModel? Find(Guid anglerId)
        => _anglers.FirstOrDefault(a => a.Id == anglerId);

    public string GetDisplayName(Guid anglerId)
        => Find(anglerId)?.Name ?? UnknownAnglerName;
}
