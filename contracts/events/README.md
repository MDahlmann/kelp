# Golden event samples

One JSON payload per pub/sub event, matching the event table in
[Spec: kelp fishing-trip logger](https://github.com/MDahlmann/kelp/issues/15) (from
[Dapr building blocks and event contracts](https://github.com/MDahlmann/kelp/issues/7)). Each file is the event's
`data` only, without the CloudEvents envelope.

Services share no event records (ADR 0003). These files are the reference every copy is checked against:

- the **publisher's** tests assert that its record serialises to exactly its sample;
- each **subscriber's** tests assert that the sample deserialises into its own copy with no missing fields.

| File | Topic | Publisher | Subscribers |
|---|---|---|---|
| `trip-started.json` | `trip-started` | Trips | Feed, Catches, Trips |
| `trip-finished.json` | `trip-finished` | Trips | Feed, Catches |
| `catch-logged.json` | `catch-logged` | Catches | Feed, Trips, Catches |
| `trip-conditions-captured.json` | `trip-conditions-captured` | Trips | Feed |
| `catch-conditions-captured.json` | `catch-conditions-captured` | Catches | Feed |
| `feed-entry-upserted.<kind>.json` | `feed-entry-upserted` | Feed | Gateway (and the Client, which reads the relayed entry) |

## Conventions

- **camelCase** field names, which is what ASP.NET Core and `DaprClient` serialise with (`JsonSerializerDefaults.Web`).
- **Enums as strings**: Species is its code (`RainbowTrout`), Feed entry Kind is `TripStarted` / `CatchLogged` /
  `TripFinished`. Web defaults alone write enums as numbers, so a test serialising a record with an enum needs
  `JsonStringEnumConverter`, as the services' JSON setup adds.
- **Ids** are Guids. All samples describe the same Trip, Catch and Angler, so they read as one story.
- **Timestamps** are `DateTimeOffset` in UTC, which serialise with a `+00:00` offset. They have no fractional seconds,
  so a test can build a record with the same values and compare.
- **Optional fields have realistic values**, so a subscriber's "no missing fields" check has something to check.
  `lengthCm`, `weightKg` and `temperatureC`/`windSpeedMs` are decimals; `windDirectionDeg`, `weatherCode` (WMO) and
  `catchCount` are integers.
- **Conditions** are `temperatureC, windSpeedMs, windDirectionDeg, weatherCode, observedAt`: °C, metres per second,
  degrees and a WMO weather code. The samples set `observedAt` to the start of the Open-Meteo hourly slot that contains
  the recorded time. That's an example value, not a rule.
- **No display names and no locations** in any event. The Spot names are ASCII so that the default JSON encoder doesn't
  escape them.

## Feed entry: one sample per Kind

`feed-entry-upserted` carries the full Feed entry, in the same shape `GET /api/feed` returns. One entry can only be one
Kind, and Feed's domain rules forbid some combinations (a TripStarted entry has no CatchId, a TripFinished entry has no
Conditions). So there is **one sample per Kind** rather than one sample with every field filled in:

- `feed-entry-upserted.trip-started.json`
- `feed-entry-upserted.catch-logged.json`
- `feed-entry-upserted.trip-finished.json`

Each sample has **every field of the shape**, with `null` for the fields its Kind doesn't use:

| Field | TripStarted | CatchLogged | TripFinished |
|---|---|---|---|
| `id`, `kind`, `anglerId`, `occurredAt`, `tripId` | ✓ | ✓ | ✓ |
| `catchId` | null | ✓ | null |
| `spotName` | ✓ (the Trip's) | ✓ (the Catch's) | null (`trip-finished` carries none) |
| `species`, `lengthCm`, `weightKg` | null | ✓ | null |
| `startedAt`, `finishedAt`, `catchCount` | null | null | ✓ |
| `conditions` | ✓ once captured | ✓ once captured | null |

`occurredAt` is the event's own timestamp: `startedAt` of `trip-started`, `loggedAt` of `catch-logged`, `finishedAt` of
`trip-finished`. The TripStarted and CatchLogged samples show the entry after its Conditions were captured; before that
`conditions` is `null`.
