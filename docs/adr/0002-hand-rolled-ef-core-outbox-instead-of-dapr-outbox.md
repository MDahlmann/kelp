# Hand-rolled EF Core outbox instead of Dapr's outbox

Trips and Catches must save a change and publish its event together, or Feed and Catches' copy of the Trips drift. Dapr has a built-in transactional outbox, but it only covers data stored in a Dapr transactional state store. kelp's data lives in EF Core databases, because the services need queries (Trips by Angler, Catches of a Trip, the Feed newest-first, every active Trip) that a key/value state store handles poorly. So each publishing service writes its events to its own `OutboxMessages` table in the same `SaveChanges` as the entity, and a `BackgroundService` publishes unsent rows through `DaprClient` and marks them sent.

## Consequences

- Delivery is at-least-once. A crash between publishing and marking a row sent republishes it, so every subscriber must be idempotent.
- The publisher sets the CloudEvent id to the outbox row id, so every copy of an event carries the same id.
- The generic outbox (`OutboxMessage`, the helper and the `OutboxPublisher`) lives once in `Kelp.ServiceDefaults`, which Trips and Catches use. Each repository writes its rows with `AddToOutbox(...)`. (Amended by [ADR 0003](0003-services-share-plumbing-never-contracts-or-domain-types.md), which narrowed "services share no code" to "services share no contracts or domain types".)
- Moving the data into a Dapr state store to get the built-in outbox would mean giving up those queries. It isn't a drop-in swap.
