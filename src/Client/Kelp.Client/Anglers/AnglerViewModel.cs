namespace Kelp.Client.Anglers;

/// <summary>One Angler from <c>anglers.json</c>: a fixed id and a first name.</summary>
public record AnglerViewModel(Guid Id, string Name);
