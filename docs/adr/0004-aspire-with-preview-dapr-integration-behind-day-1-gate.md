# Aspire with a preview Dapr integration, behind a day-1 go/no-go gate

kelp is started locally by .NET Aspire. Aspire starts each app with its Dapr sidecar through `CommunityToolkit.Aspire.Hosting.Dapr`. We chose it over `dapr run -f` and docker-compose for one-F5 startup, containers provisioned with injected connection strings, and a dashboard whose traces show service-invocation and pub/sub hops during the demo. The trade-off is that the Toolkit's Dapr package has been preview-only since 13.1: the last stable release is 13.0.0, for Aspire 13.0, and it is tested only against Dapr 1.15, while the dev machine runs Dapr 1.17.4. No current, stable and tested combination exists.

## Considered Options

- **`dapr run -f`**: first-party and stable, but no integrated F5, no dashboard, and the databases have to be started by hand. This is the fallback.
- **docker-compose**: stable, but needs a Dockerfile per app plus about two compose services per app, and debugging inside containers is slow. Too heavy for a two-week build.

## Consequences

- The first build slice is a walking skeleton that must go green by the end of 2026-11-26. It needs two services with sidecars, one service invocation, one pub/sub message on RabbitMQ including resiliency retry and dead-letter, environment variables reaching the sidecars for the env secret store, and container ports bound to 127.0.0.1.
- Combinations are tried in this order: (A) Aspire 13.0 + Toolkit 13.0.0, then (B) Aspire 17 + the latest Toolkit preview, then a fallback to `dapr run -f` with a small compose file for the containers.
- Whichever combination passes is pinned exactly in `Directory.Packages.props`, together with Dapr runtime 1.17.4, so nobody (human or agent) silently pulls a different preview.
- All Dapr component YAML lives in `dapr/components/` and every sidecar reads only that folder. A fallback to `dapr run -f` therefore reuses the components unchanged.
