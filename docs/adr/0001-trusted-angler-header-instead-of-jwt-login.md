# Trusted Angler header instead of JWT login

`CODING_STANDARDS.md` defaults to JWT bearer tokens with refresh tokens and PBKDF2-hashed passwords. kelp deliberately doesn't do that. It is a local-only demo for a handful of friends with a two-week deadline, and full login would cost days without exercising the Dapr building blocks the course is about. Instead, Anglers pick themselves from a fixed list (`anglers.json` in the Blazor client, with no passwords). The client sends the chosen Angler's id in an `X-Angler-Id` header on every request, and the services trust it. A missing or malformed header returns `401`. The id is not checked against the Angler list.

## Consequences

- Anyone who can reach the services can act as any Angler, including an id that matches no Angler. This is acceptable only while the app runs locally for the demo.
- Every service reads the acting Angler only through `ICurrentAngler`, never the header directly. Before any web deployment, replace the header with real login. That should only change `ICurrentAngler` (read the `sub` claim), each service's auth setup (`AddJwtBearer`), the client's login screen and HTTP handler, and add a token issuer. Endpoints, domain rules, events and stored data stay as they are.
- Browsers can't set headers on a WebSocket, so the live Feed hub on the gateway takes the Angler id from SignalR's `access_token` query string instead, and rejects connections without one (`401`). It is just as trusted as the header. A real login would put the JWT in that same place.
- The gateway also hosts the Dapr subscription endpoint for `feed-entry-upserted`, on the same origin as the browser, with no app API token. Anyone who can reach the gateway can post a fake Feed entry and have it broadcast to every open Feed. This is the same trust level as the header and needs fixing at the same time (Dapr's `APP_API_TOKEN`, checked on that endpoint).
- The own-Trip rule (an Angler logs Catches on, and finishes, only their own active Trip, otherwise `403`) is a checked domain rule now, so it carries over unchanged.
