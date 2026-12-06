# kelp demo

The checklist, the click-by-click script and where each Dapr building block is shown. The Feed is not live: another
Angler's activity shows up when the Feed is reloaded (open the 📰 Feed tab again, or press F5).

## Addresses

| What | Where | Sign-in |
|---|---|---|
| kelp (the Gateway serves the client) | http://localhost:5100 | Pick an Angler |
| Aspire dashboard | https://localhost:17100 | Opens signed in when the AppHost starts it; otherwise use the login URL the AppHost prints |
| RabbitMQ management UI | http://localhost:15672 | `guest`, with the password below |
| RedisInsight | Changes every run: the `redisinsight` resource's URL in the Aspire dashboard | Already connected to `redis` |
| Dapr component YAML | `dapr/components/pubsub.yaml`, `dapr/components/statestore.yaml`, `dapr/components/secretstore.yaml` | |

To see the RabbitMQ password: `dotnet user-secrets list --project src/AppHost/Kelp.AppHost`. The Aspire dashboard
also shows it, on the `rabbitmq-password` parameter.

## Pre-demo checklist

- [ ] **1–2 days before:** start the AppHost and run the seed from the repo root: `dotnet run tools/seed.cs` (or
      `-- --batch 1` one day and `-- --batch 2` the next). It prints `Newest Feed entries:` with counts when done. Run
      it once only: it has no idempotency, so a second run creates every Trip again. Stop the AppHost afterwards; the
      data stays in the Postgres volumes.
- [ ] Docker Desktop is running.
- [ ] Windows location services are on (Settings → Privacy & security → Location), or no Trip or Catch gets Conditions.
- [ ] **10 minutes before:** start `Kelp.AppHost` (F5 in Visual Studio, or
      `dotnet run --project src/AppHost/Kelp.AppHost`). Wait until every resource in the Aspire dashboard is Running,
      and open http://localhost:5100 once to see the seeded Feed.
- [ ] Two browser contexts are open on http://localhost:5100, each with its Angler picked:
  - a normal window as **Angler A** (e.g. Mikkel),
  - an InPrivate window as **Angler B** (e.g. Sofie).
  
  In each, allow location for `localhost` when asked (or allow it beforehand in the site settings).
- [ ] Tabs open: the Aspire dashboard (Resources and Traces), the RabbitMQ UI (Queues and Streams), RedisInsight, and
      `dapr/components/statestore.yaml` in the editor.
- [ ] A phone hotspot is ready. Conditions come from Open-Meteo on the internet: if the room's Wi-Fi fails, Trips and
      Catches still work but get no Conditions.

## Script

### 1. A starts a Trip and logs two Catches; B sees them on reload

1. **A:** tap **🚣 Start Trip**, type a Spot name (e.g. "The old pier") and tap **Start Trip**. The green banner
   "🟢 Your Trip is active …" appears.
2. **A:** tap **🐟 Log Catch**, pick a Species, type a length, tap **Log Catch**. Do it again with another Species.
3. **B:** open the 📰 Feed tab (or press F5). "🚣 Mikkel started a Trip at The old pier" and the two "🐟 Mikkel
   caught a …" are at the top, perhaps without their Conditions yet.
4. **B:** a few seconds later, reload again. The Conditions line (temperature, wind, sky) is filled in under the Trip
   start and each Catch. Conditions are captured just after the Trip or Catch is saved.

### 2. A finishes the Trip; B opens A's Trip Detail through the Bff

1. **A:** tap the green banner to open the Trip, tap **🏁 Finish Trip**, then **Finish Trip** in the sheet.
2. **B:** reload the Feed. "🏁 Mikkel finished a Trip" is at the top, with "2 Catches · <duration>" under it.
3. **B:** tap any of A's entries. Trip Detail opens with the Trip, its Conditions and both Catches. That page is one
   call, `GET /api/views/trip-detail/{tripId}`, which the Bff answers by asking Trips and Catches at the same time.
4. Show the trace (see **Service invocation** below).

### 3. Stop Feed, log a Catch, restart Feed

Stop the **sidecar** as well as the app. If only `feed` stopped, its sidecar would go on taking messages off the queue
and failing to deliver them (its app port is Aspire's proxy, which stays open), and after about five attempts they
would be dropped instead of waiting in RabbitMQ.

1. **A:** start a new Trip (🚣 Start Trip), so there is something to log a Catch on.
2. **Aspire dashboard → Resources:** stop `feed` (⋯ / ■ Stop), then stop `feed-dapr-cli`.
3. **RabbitMQ UI → Queues and Streams:** the five `feed-…` queues now show **Consumers 0**.
4. **A:** log a Catch. It saves as normal and the banner's Catch count goes up: Trips and Catches don't need Feed.
5. **RabbitMQ UI:** `feed-catch-logged` shows **Ready 1** and `feed-catch-conditions-captured` soon shows **Ready 1**.
   They are waiting for Feed. The `trips-…` and `catches-…` queues have consumers and stay at 0.
   (Don't reload the Feed now: with Feed down it shows "Couldn't load the Feed".)
6. **Aspire dashboard:** start `feed` and wait until it is **Running**, then start `feed-dapr-cli`. Feed first, so the
   sidecar finds its app ready.
7. **RabbitMQ UI:** the `feed-…` queues have a consumer again and drop back to Ready 0 (the message rates graph shows
   the deliveries).
8. **B:** reload the Feed. A's Catch is there, with its Conditions.

### 4. Stop Conditions, start a Trip, watch it dead-letter

This is a real outage: no fail switch. Unlike step 3, stop only the app and leave `conditions-dapr-cli` running, so
Trips' calls reach the sidecar and fail there.

1. **A:** finish the active Trip, if there is one (a new Trip can't start while one is active).
2. **Aspire dashboard → Resources:** stop `conditions` (⋯ / ■ Stop).
3. **A:** start a Trip. It saves as normal: Conditions are captured after the start is committed.
4. **RabbitMQ UI → Queues and Streams:** wait for `conditions-dead-letter` to go from **Ready 0** to **Ready 1**. It
   took **about 2½ minutes** (2 min 39 s measured): every delivery of `trip-started` from the `trips-trip-started`
   queue retries the Conditions call, and the delivery itself is retried about five times
   (`dapr/components/resiliency.yaml`) before Dapr dead-letters it. Talk through **Where each building block is
   shown** meanwhile.
5. **Read the letter:** click `conditions-dead-letter` → **Get messages**, set **Ack mode** to
   **Nack message requeue true** (so reading doesn't remove it) and click **Get Message(s)**. The payload is the
   original CloudEvent: `"topic":"trip-started"`, `"source":"trips"` and the Trip's `tripId` under `data`. **Ready**
   is still 1 afterwards.
6. **Aspire dashboard:** start `conditions` again.
7. **B:** reload the Feed. A's new Trip shows "—" for Conditions, and stays that way: nothing replays a dead letter.

Logging a Catch while `conditions` is stopped should work the same way, with a `catch-logged` letter carrying the
`catchId`, but only the Trip path has been run and timed. The letters are persistent messages, so they are still in the queue after the AppHost (and RabbitMQ) is restarted,
until the RabbitMQ volume is deleted (**Reset**).

## Where each building block is shown

### Service invocation: Aspire dashboard → Traces

Every browser call goes Gateway → its Dapr sidecar → the target app's sidecar → the app.

- **Gateway → Trips:** the trace named `gateway: POST /api/trips/{**rest}` from step 1. Its spans run `gateway` →
  `gateway-dapr-cli` (`CallLocal/trips/api/trips`) → `trips-dapr-cli` → `trips`.
- **Trips → Conditions:** captured after the start is committed, so it is a second trace, started by Trips' outbox
  (`trips: POST`). It shows the `trip-started` publish fanning out to `trips`, `catches` and `feed`, and then
  `trips-dapr-cli: CallLocal/conditions/api/conditions` → `conditions-dapr-cli` → `conditions`. Filter Traces by
  `conditions` to find it.
- **The Bff fan-out:** the trace named `gateway: GET /api/views/{**rest}` from step 2: `gateway` → `bff`, then two
  spans side by side from `bff-dapr-cli`, `CallLocal/trips/api/trips/{id}` and `CallLocal/catches/…`.

### Pub/sub: RabbitMQ UI

- **Exchanges:** one fanout exchange per topic: `trip-started`, `catch-logged`, `trip-finished`,
  `trip-conditions-captured`, `catch-conditions-captured`.
- **Queues and Streams:** one queue per subscribing app and topic, named `<app>-<topic>`: `trips-…`, `catches-…`,
  `feed-…`. Open one (e.g. `feed-catch-logged`) for its message rates; step 3 is where they move.
- **Dead letters:** the four Conditions-related subscriptions (Trips' `trip-started`, Catches' `catch-logged`, and
  Feed's `trip-conditions-captured` and `catch-conditions-captured`) dead-letter to the topic
  `conditions-dead-letter` after about five attempts (`dapr/components/resiliency.yaml`). The durable
  `conditions-dead-letter` queue, bound to the exchange of the same name, keeps them: it shows **Consumers 0**, because
  nothing subscribes (a subscriber would acknowledge and empty it). The AppHost declares the exchange, queue and binding
  through the management API before any sidecar starts (`src/AppHost/Kelp.AppHost/DeadLetterQueue.cs`), so they are
  there on a fresh start. Step 4 fills it.

### State store: RedisInsight

- Open the `redis` database and filter keys by `conditions*`. Each Conditions answer is cached as a hash named
  `conditions||conditions:<lat>:<lon>:<yyyy-MM-ddTHH>` (Dapr prefixes the app id `conditions||`; the coordinates are
  rounded to two decimals and the hour is UTC).
- Select a key: the TTL starts at 900 seconds (15 minutes) and counts down. Two Catches logged near each other in the
  same hour share one key.
- Only Conditions can use this store: see `scopes` in `dapr/components/statestore.yaml`.

### Secret store: the component YAML

- `dapr/components/secretstore.yaml` declares the `envsecrets` store (`secretstores.local.env`).
- `dapr/components/pubsub.yaml` (RabbitMQ password) and `dapr/components/statestore.yaml` (Redis password) read
  their password through `secretKeyRef`, with `auth.secretStore: envsecrets`. No password is in the repo: the AppHost
  generates them into its user-secrets and passes them to each sidecar as `RABBITMQ_PASSWORD` and `REDIS_PASSWORD`
  (`src/AppHost/Kelp.AppHost/AppHost.cs`, `ConfigureSidecar`).

## Reset

1. Stop the AppHost and wait until its containers are gone (`docker ps`).
2. Delete the data volumes (`docker volume ls` lists them as `kelp.apphost-<hash>-…`):
   ```
   docker volume rm kelp.apphost-<hash>-trips-db-data kelp.apphost-<hash>-catches-db-data kelp.apphost-<hash>-feed-db-data kelp.apphost-<hash>-rabbitmq-data
   ```
   The RabbitMQ volume holds no
   Trips or Catches, but deleting it also clears queues left behind by old branches, so the RabbitMQ UI shows only
   today's, and empties `conditions-dead-letter` (the AppHost declares it again on start). Redis has no volume.
3. Start the AppHost (the databases are migrated on startup) and seed again: `dotnet run tools/seed.cs`.
