# Research: local orchestration options for .NET 10 + Dapr

Ticket: [#4](https://github.com/MDahlmann/kelp/issues/4). This file answers the research question only. The decision is made in [#10](https://github.com/MDahlmann/kelp/issues/10).
Researched 2026-11-24 against primary sources (Dapr docs and releases, aspire.dev, CommunityToolkit/Aspire repo and releases, NuGet, Microsoft Learn).

**The setup to run:** four ASP.NET Core services (Trips, Catches, Conditions, Feed), each with a Dapr sidecar, plus a Blazor WASM client, EF Core databases and a pub/sub broker, all on one Windows 11 laptop.

## Current state (late November 2026)

- **Dapr runtime:** the latest stable release is v1.19.2, published 2026-11-19 ([dapr/dapr releases](https://github.com/dapr/dapr/releases)).
- **Dapr .NET SDK:** v1.19.0 was published 2026-10-22, and its changelog adds ".NET 11 preview" support ([dapr/dotnet-sdk releases](https://github.com/dapr/dotnet-sdk/releases)). The CommunityToolkit 13.5/13.6 releases moved to `Dapr.AspNetCore`/`Dapr.Client` 1.18.x ([CT releases](https://github.com/CommunityToolkit/Aspire/releases)), so the 1.18+ SDK is used alongside Aspire 13 on .NET 10.
- **Aspire:** Aspire 17.0 was released 2026-11-17 and "raises its minimum supported .NET version to .NET 10" ([What's new in Aspire 17](https://aspire.dev/whats-new/aspire-17/)). Aspire 13.x also supports .NET 10.
- **The Aspire Dapr integration moved to CommunityToolkit:**
  - `Aspire.Hosting.Dapr` is deprecated. Its last version is 9.1.0 (Feb 2025), and its NuGet page says: "We recommend using the CommunityToolkit.Aspire.Hosting.Dapr package going forward" ([NuGet](https://www.nuget.org/packages/Aspire.Hosting.Dapr)).
  - The current docs page is badged "Community Toolkit" ([aspire.dev Dapr get started](https://aspire.dev/integrations/frameworks/dapr/dapr-get-started/)).
- **`CommunityToolkit.Aspire.Hosting.Dapr` maturity (main risk for this option):**
  - **Last stable release:** 13.0.0 (2025-11-25). It targets net8.0, net9.0 and net10.0 and depends on Aspire.Hosting >= 13.0.0 ([NuGet](https://www.nuget.org/packages/CommunityToolkit.Aspire.Hosting.Dapr)).
  - **Demoted to preview since 13.1.0:** the release notes say no code changed, but CI tests were failing for reasons the maintainers could not identify ([CT v13.1.0 release](https://github.com/CommunityToolkit/Aspire/releases)). Every later version is beta/preview, including 13.6.x and 17.0.0-preview.1 (2026-11-20).
  - **Tested Dapr versions are stale:** the README still lists Dapr runtime 1.15.3 and CLI 1.15.0 as tested, and says "Aspire is only tested for compatibility with the most recently stable version of Dapr" ([README](https://github.com/CommunityToolkit/Aspire/tree/main/src/CommunityToolkit.Aspire.Hosting.Dapr)).
  - **Known gap:** the aspire.dev page notes one test is skipped because of a "capability-dispatch issue". It affects referencing components from project resources, but only in TypeScript AppHosts ([dapr-host](https://aspire.dev/integrations/frameworks/dapr/dapr-host/)).
- **Dapr multi-app run on Windows:** supported since Dapr 1.12 (Oct 2023), which added Windows support for both `dapr run -f` and `dapr stop -f` ([Dapr v1.12 blog](https://blog.dapr.io/posts/2023/10/11/dapr-v1.12-is-now-available/), [dapr/cli#1220](https://github.com/dapr/cli/issues/1220)). The self-hosted mode carries no preview label; only Kubernetes multi-app run is preview ([multi-app overview](https://docs.dapr.io/developing-applications/local-development/multi-app-dapr-run/multi-app-overview/)).
- **Dapr VS Code extension:** deprecated. It stays on the marketplace but gets no updates ([Dapr VS Code docs](https://docs.dapr.io/developing-applications/local-development/ides/vscode/vscode-how-to-debug-multiple-dapr-apps/)).

## Option A: Aspire AppHost + CommunityToolkit Dapr integration

- **Setup:**
  - Add an AppHost project, then `aspire add CommunityToolkit.Aspire.Hosting.Dapr`.
  - In code: `builder.AddDapr()`, `AddDaprStateStore("statestore")`, `AddDaprPubSub("pubsub")`, then per project `.WithDaprSidecar(s => s.WithReference(stateStore).WithReference(pubSub))` ([dapr-host](https://aspire.dev/integrations/frameworks/dapr/dapr-host/)).
  - The Dapr CLI and `dapr init` are prerequisites ([get started](https://aspire.dev/integrations/frameworks/dapr/dapr-get-started/)).
- **Provisioning:**
  - Backing services are Aspire resources. The docs show `AddRedis("redis")`, with the endpoint passed to the component as `redisHost` metadata via `WithMetadata`.
  - EF Core databases (Postgres/SQL Server) can be added the same way with Aspire's own hosting integrations, which also inject connection strings.
  - Without explicit metadata, the docs do not say what backend a component uses, so plan to wire the backend explicitly.
- **F5/debug:** press F5 on the AppHost to start every service with the debugger attached, plus containers and sidecars.
  - Sidecars show as resources (e.g. `api-dapr`) with logs, endpoints and status in the Aspire dashboard.
  - The integration injects `DAPR_HTTP_ENDPOINT`/`DAPR_GRPC_ENDPOINT` into each app ([dapr-connect](https://aspire.dev/integrations/frameworks/dapr/dapr-connect/)).
- **Blazor WASM:**
  - Model the client as a project resource; standalone WASM is served by a host project or dev server.
  - The browser cannot call Dapr directly, so the client still needs an HTTP entry point (gateway or service). That is out of scope here; see the browser-access ticket.
- **Maturity on .NET 10:**
  - Aspire itself is first-class on .NET 10.
  - The Dapr integration is community-maintained, preview since 13.1, and officially tested against an old Dapr (1.15).
  - Stable 13.0.0 does run on .NET 10 but pins you to Aspire 13.0.x.
  - Using Aspire 17 means a 17.0.0 preview package.

## Option B: `dapr run -f` (multi-app run)

- **Setup:**
  - Run `dapr init` (installs Redis, Zipkin, placement and scheduler containers by default).
  - Write one `dapr.yaml` listing each app with `appID`, `appDirPath`, `appPort`, `command` (e.g. `["dotnet","run"]`), `env`, and `resourcesPaths` for component YAML ([template reference](https://docs.dapr.io/developing-applications/local-development/multi-app-dapr-run/multi-app-template/)).
  - Start with `dapr run -f .`; stop with `dapr stop -f .`.
- **Provisioning:**
  - The broker comes from `dapr init` (Redis) or hand-written component YAML.
  - Databases are not provisioned by Dapr: run them yourself, e.g. a `docker run`/compose file for Postgres, or SQL Server LocalDB on Windows.
- **F5/debug:**
  - There is no integrated F5. Apps start via CLI, so you attach the debugger to the `dotnet` processes.
  - Alternatively, hand-write VS Code `launch.json`/`tasks.json` compound configs that start `daprd` per app. The extension that scaffolded these is deprecated ([VS Code debug docs](https://docs.dapr.io/developing-applications/local-development/ides/vscode/vscode-how-to-debug-multiple-dapr-apps/)).
  - Logs go to `.dapr/logs` per app plus the console. The Dapr Dev Dashboard shows sidecars, components and logs ([overview](https://docs.dapr.io/developing-applications/local-development/multi-app-dapr-run/multi-app-overview/)).
- **Maturity:** the most "official Dapr" path. It is first-party, stable for self-hosted mode, works on Windows since 1.12, and has no .NET-version coupling. One Windows caveat: `unixDomainSocket` is not available on Windows.

## Option C: docker-compose

- **Setup:**
  - Write a Dockerfile per service.
  - In `docker-compose.yml`, give each app a separate `daprd` service with `network_mode: "service:<app>"`, plus `placement` (`daprio/placement`, 50006) and `scheduler` (`daprio/scheduler`, 50007) services, and mount the components folder to match `--resources-path` ([Dapr self-hosted with Docker](https://docs.dapr.io/operations/hosting/self-hosted/self-hosted-with-docker/)).
  - This is the most YAML of the three: roughly 2 services per app plus infrastructure.
- **Provisioning:** Redis/RabbitMQ and databases are ordinary compose services, which makes this the most explicit and reproducible option. The scheduler data store in the sample is non-persistent and meant for dev/test.
- **F5/debug:**
  - Visual Studio Container Tools: set the docker-compose project as the startup project, and F5 debugs all containers.
  - Launch profiles choose which services start with or without the debugger. VS 17.13+ honours `depends_on`/healthcheck via `DependencyAwareStart` ([VS multi-container](https://learn.microsoft.com/en-us/visualstudio/containers/tutorial-multicontainer?view=vs-2022), [launch profiles](https://learn.microsoft.com/en-us/visualstudio/containers/launch-profiles?view=vs-2022)).
  - Debugging inside containers is slower to iterate than with local processes.
- **Maturity:** stable, documented by Dapr, and independent of .NET version. It is also closest to a later VPS/Docker deployment, though hosting is out of scope.

## Trade-off summary

| | Aspire + CT Dapr | `dapr run -f` | docker-compose |
|---|---|---|---|
| Setup effort | Low (C# AppHost, few lines) | Low (one YAML + `dapr init`) | High (Dockerfiles + sidecar per app) |
| F5 / debug | Best: one F5, dashboard, logs, traces | Weak: attach to process / hand-made launch configs | Good in Visual Studio, slower loop |
| DB + broker provisioning | Aspire resources (containers, connection strings injected) | Broker via `dapr init`; DBs manual | Compose services, explicit |
| Dapr support status | Community, **preview since 13.1**, tested vs Dapr 1.15 | First-party, stable (self-hosted) | First-party docs, stable |
| .NET 10 | Aspire 13/17 yes; CT Dapr stable only at 13.0.0 | Independent | Independent |
| Demo risk | Package breakage/version skew | Manual DB startup steps | Docker build times, container debugging |

## Open points for #10

- Pin Aspire 13.0.x + CT Dapr 13.0.0 (stable) vs a newer preview? Smoke-test sidecars + pub/sub on this laptop early whichever is chosen.
- Fallback: Aspire for databases/broker/dashboard while running sidecars via `dapr run -f`? This is plausible, but no primary source documents the hybrid.
