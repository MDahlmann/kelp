namespace Kelp.ServiceDefaults.Anglers;

/// <summary>
/// Marks an endpoint that is called by the system (Dapr, another service) rather than an Angler, so it needs no
/// <c>X-Angler-Id</c> header.
/// </summary>
public sealed class SystemEndpointMetadata;
