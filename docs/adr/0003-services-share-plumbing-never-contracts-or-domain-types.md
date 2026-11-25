# Services share technical plumbing, never contracts or domain types

kelp's services (Trips, Catches, Feed, Conditions, Bff) don't reference each other's projects, Contracts included. Each one keeps its **own copy** of the event, Conditions and HTTP response records it reads, and declares only the fields it uses. A shared contracts package would force services to build and deploy together and would turn every field change into a change for all of them. Those are the costs microservices exist to avoid. The one shared project is `Kelp.ServiceDefaults`, and it holds only technical plumbing: identity header handling, header forwarding, the exception handler, Dapr/JSON setup and the generic outbox. Sharing infrastructure is safe, because it describes how services run, not what they mean.

## Considered options

- **A shared contracts/events package**: one source of truth for event shapes, but it couples every service's build to every change.
- **A shared exceptions project** (so one handler could map every service's exceptions): rejected as the first step toward a shared domain kernel. Each service keeps its own exception types and registers them with the shared handler.
- **Sharing no code at all** (the first version of this rule): rejected because five drifting copies of identical plumbing are worse than one library that contains no domain types.

## Consequences

- **A renamed or retyped field fails silently**: the consumer just reads a default value. The event table in [Dapr building blocks and event contracts](https://github.com/MDahlmann/kelp/issues/7) is the reference every copy must match, so check copies against it when an event changes.
- The rule is enforced by convention, not by tooling: one `Kelp.slnx` holds every project, and a `ProjectReference` across services would compile. See `CODING_STANDARDS.md` §12.
- The Blazor client and the BFF are the exception. They reference the backends' `Kelp.<X>.Contracts` projects, because they consume most of each response and are always rebuilt with the APIs they show.
- Nothing domain-shaped may go into `Kelp.ServiceDefaults`. Once one entity or event lands there, the boundary has started to erode.
