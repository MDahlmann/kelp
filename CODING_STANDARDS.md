# Coding Standards

These standards describe how code in this repository MUST be written.
Follow them literally, and when something isn't covered, copy the nearest existing pattern in the codebase rather than
inventing a new one.

In examples, `MyApp` stands for the solution/service name.

---

## 1. Tech stack

| Concern | Choice |
|---|---|
| Runtime | .NET 10 (`net10.0`), C# 14 |
| API style | ASP.NET Core **Minimal APIs** |
| Persistence | EF Core (provider chosen per project) |
| HTTP clients (external APIs and client→API) | **Refit** (`Refit` + `Refit.HttpClientFactory`) |
| Auth | JWT bearer tokens + refresh tokens |
| API docs (dev only) | OpenAPI + Swagger UI |
| Config / secrets | `appsettings.json` + .NET user-secrets + Options pattern |
| Front end (if present) | Blazor WebAssembly |
| Tests | xUnit v3, Moq, `Microsoft.AspNetCore.Mvc.Testing` |

- MUST NOT add MediatR, AutoMapper, FluentValidation or a similar library to replace something the codebase
  already does by hand (dispatching, mapping, validation). Ask first if you think one is needed.

---

## 2. Solution structure (Clean Architecture)

```
MyApp.Domain            Entities, domain factories, domain service interfaces, DomainException. No EF, no ASP.NET.
MyApp.Application       Commands, queries, handler/dispatcher abstractions, repository interfaces, command handlers.
MyApp.Infrastructure    DbContext, migrations, repositories, query handlers, dispatchers, service implementations.
MyApp.API               Program.cs, endpoint mapping, Refit interfaces for external APIs, startup extensions.
MyApp.Shared            Request/response contracts and enums shared across layers (and with a client).
MyApp.Client            (optional) Blazor WebAssembly front end. References Shared only.

MyApp.Domain.Tests / MyApp.Application.Tests / MyApp.Infrastructure.Tests / MyApp.API.Tests
```

### Dependency rules (MUST)

| Project | May reference |
|---|---|
| Shared | nothing |
| Domain | Shared |
| Application | Domain, Shared |
| Infrastructure | Application, Domain, Shared |
| API | Application, Domain, Infrastructure, Shared |
| Client | Shared only |

- Domain MUST NOT reference EF Core, ASP.NET or any infrastructure package. The one allowed exception is
  `System.ComponentModel.DataAnnotations` for `[Timestamp]`.

### Feature folders

Inside every layer, group code **by feature**, not by technical type, and use the same feature name in every layer.
Commands and queries for a feature sit side by side in the same folder:

```
MyApp.Domain/Users/User.cs, UserFactory.cs, IPasswordHasher.cs
MyApp.Application/Users/CreateUserCommand.cs, CreateUserCommandHandler.cs, GetAllUsersQuery.cs, IUserRepository.cs
MyApp.Infrastructure/Users/UserRepository.cs, GetAllUsersQueryHandler.cs
MyApp.API/Endpoints/UserEndpoints.cs
MyApp.Shared/Models/UserModels/CreateUserRequest.cs, UserResponse.cs
```

Cross-cutting types live in the root of their project:
- `ICommand`, `IQuery`, the dispatchers and `ConcurrencyException` in Application,
- `DomainException` in Domain.

---

## 3. General C# style

### Formatting
- Use **file-scoped namespaces** (`namespace MyApp.Application.Users;`).
- Put long fluent/LINQ chains one call per line:

```csharp
return await _db.Users
    .AsNoTracking()
    .Select(u => new UserResponse(u.Id, u.Username, u.Role, u.EmployeeNumber, u.RowVersion))
    .ToListAsync();
```

- A single-statement guard `if` may omit braces and sit on one line:
  `if (user == null) return;`. Anything longer uses braces.

### Naming

| Element | Convention | Example |
|---|---|---|
| Async methods | **`Async` suffix**, always | `GetByIdAsync`, `HandleAsync` |
| Commands / handlers | `<Verb><Noun>Command`, `<Verb><Noun>CommandHandler` | `UpdateUserCommand` |
| Queries / handlers | `Get<Noun>Query`, `Get<Noun>QueryHandler` | `GetAllUsersQuery` |
| Own API contracts | `<Action><Noun>Request` / `<Noun>Response` | `CreateUserRequest`, `UserResponse` |
| Models mirroring an external API | `<Noun>DTO` | `ProjectDTO` |
| Client form/view models | `<Noun>Model`, `<Noun>ViewModel` | `UpdateUserModel`, `UserViewModel` |
| Endpoint classes | `<Feature>Endpoints` with `Map<Feature>Endpoints()` | `UserEndpoints` |

- Use `nameof(...)` instead of string literals for parameter names, roles and policy names.

### Types and nullability
- Nullable reference types are on. Don't silence them with `!` except:
  - the `= null!` pattern on `[Inject]` properties in Blazor, and
  - values guaranteed by startup configuration.
- Use **records** for immutable data: commands, queries, requests, responses and value objects (`PasswordHash`).
  - Prefer positional records: `public record DeleteUserCommand(Guid Id) : ICommand;`
  - For DTOs with many properties, `sealed record` with `required ... { get; init; }` is fine.
- Use **classes** for entities, handlers, services and repositories.
- Use collection expressions: `List<ProjectDTO> projects = [];`, `Items ?? []`.

### Dependency injection
- Use **constructor injection** and assign to `private readonly` fields.
- Primary constructors are reserved for types whose constructor only forwards to a base class
  (e.g. `public class MyAppDbContext(DbContextOptions<MyAppDbContext> options) : DbContext(options)`).
- Each layer exposes a `DependencyInjection` static class with a C# 14 **extension block** that registers that layer's
  services. Register explicitly, one line per service. Don't use assembly scanning.

```csharp
public static class DependencyInjection
{
    extension(IServiceCollection collection)
    {
        public IServiceCollection AddApplicationServices()
        {
            collection.AddScoped<UserFactory>();
            collection.AddScoped<ICommandHandler<CreateUserCommand, Guid>, CreateUserCommandHandler>();
            return collection;
        }
    }
}
```

`Program.cs` then chains them: `builder.Services.AddApplicationServices().AddInfrastructureServices();`

- Default lifetime is **Scoped**.

### Documentation
- Public abstractions (interfaces in Application, shared base types) get `/// <summary>` XML docs.

---

## 4. Domain layer

Entities protect their own invariants. Nothing outside the entity can put it in an invalid state.

```csharp
public class User
{
    public Guid Id { get; init; }
    public string Username { get; private set; }
    public UserRole Role { get; private set; }

    // Parameterless constructor for EF purposes
#pragma warning disable CS8618
    private User() { }
#pragma warning restore CS8618

    private User(string username, PasswordHash hashedPassword, UserRole role, int employeeNumber)
    {
        ValidateUsername(username);
        if (employeeNumber <= 0) throw new DomainException("Employee number must be higher than zero.", nameof(employeeNumber));

        Id = Guid.NewGuid();
        Username = username;
        // ...
    }

    internal static User CreateUser(string username, PasswordHash hashedPassword, UserRole role, int employeeNumber)
        => new User(username, hashedPassword, role, employeeNumber);

    public void Update(string username, UserRole role)
    {
        ValidateUsername(username);
        Username = username;
        Role = role;
    }

    private static void ValidateUsername(string username) { /* throws DomainException */ }
}
```

Rules not shown in the example:
- When creating an entity needs services (hashing, uniqueness checks), use a **factory class** in the Domain
  (`UserFactory`) that receives domain interfaces by constructor injection and exposes `CreateAsync(...)`.
- A method that needs a service for one operation receives it as a parameter:
  `user.SetPassword(password, passwordHasher)`.
- Each validation rule lives in exactly **one** place. Factories call the entity's `Validate<Thing>` method instead of
  repeating the rule.
- `DomainException` carries `ParamName`.
- Contracts for infrastructure services that the domain needs (`IPasswordHasher`, uniqueness validators)
  are interfaces **in the Domain**, implemented in Infrastructure.
- IDs are `Guid` and generated in the domain (`Guid.NewGuid()`).
- Entities that several users may edit at the same time get a `RowVersion` property for **optimistic concurrency**,
  marked `[Timestamp]`. Use the database provider's native concurrency token; the property type follows the provider.

---

## 5. Application layer: hand-rolled CQRS

### Abstractions (live in the Application root)

```csharp
public interface ICommand;
public interface ICommand<out TResponse>;
public interface IQuery<out TResult>;

public interface ICommandHandler<in TCommand> where TCommand : ICommand
{
    Task HandleAsync(TCommand command);
}
public interface ICommandHandler<in TCommand, TResponse> where TCommand : ICommand<TResponse>
{
    Task<TResponse> HandleAsync(TCommand command);
}
public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query);
}

public interface ICommandDispatcher { /* DispatchAsync overloads */ }
public interface IQueryDispatcher   { Task<TResult> DispatchAsync<TQuery, TResult>(TQuery query) where TQuery : IQuery<TResult>; }
```

`CommandDispatcher` and `QueryDispatcher` (in Infrastructure) resolve the handler from `IServiceProvider`
with `GetRequiredService<...>()` and call `HandleAsync`.

### Commands (writes)
- A command is a positional `record` implementing `ICommand` or `ICommand<TResponse>`. Create commands return the new `Guid`.
- Command handlers live in **Application** and work through **repository interfaces** and **domain objects/factories**,
  never the `DbContext` directly.
- Typical flow: check preconditions → load or create the aggregate through domain methods → repository → `SaveChangesAsync()`.

```csharp
public async Task<Guid> HandleAsync(CreateUserCommand command)
{
    if (await _userRepository.UsernameExistsAsync(command.Username))
        throw new DomainException("Username already exists.", nameof(command.Username));

    var user = await _userFactory.CreateAsync(command.Username, command.Password, command.Role, command.EmployeeNumber);

    await _userRepository.AddUserAsync(user);
    await _userRepository.SaveChangesAsync();

    return user.Id;
}
```

### Queries (reads)
- A query is a `record` implementing `IQuery<TResult>`, where `TResult` is a Shared response type, never an entity.
- **Query handlers live in Infrastructure** and read directly from the `DbContext`, bypassing repositories.
  They MUST use `.AsNoTracking()` and project straight to the response type with `.Select(...)`.

### Registration
- Command handlers are registered in `Application/DependencyInjection.cs`.
- Query handlers, dispatchers, repositories and services are registered in `Infrastructure/DependencyInjection.cs`.

### Repositories
- There is one repository interface per aggregate, defined in **Application/<Feature>/I<Entity>Repository.cs**
  and implemented in **Infrastructure/<Feature>/<Entity>Repository.cs**.
- A repository exposes intention-level methods (`AddUserAsync`, `UsernameExistsAsync`, `GetByIdAsync`, `Delete`, `Update`)
  plus `SaveChangesAsync()`. It must not return `IQueryable`.
- `SaveChangesAsync` translates `DbUpdateConcurrencyException` into the Application's `ConcurrencyException`, so
  Application never sees EF types.
- For optimistic concurrency, the repository's `Update(entity, rowVersion)` sets the original `RowVersion` value from the
  client before saving.
- Lookups that might find nothing return `Task<T?>`. The **handler** decides whether that is a not-found error.

---

## 6. Infrastructure layer

- Configure EF with the **Fluent API** in `OnModelCreating`, one `modelBuilder.Entity<T>(e => { ... })` block per entity.
  - Store enums as strings: `.HasConversion<string>()`.
  - Map value objects with `OwnsOne`.
  - Declare unique constraints with `HasIndex(...).IsUnique()`.
  - Set `.ValueGeneratedNever()` on domain-generated Guid keys.
  - Use `.IsRowVersion()` for concurrency tokens.
- Use EF Core migrations, added with descriptive PascalCase names that say what changed:
  `AddEmployeeNumberToUser`, `AddRowVersionOnUserForConcurrency`.
- Crypto:
  - Hash passwords with PBKDF2 (`Rfc2898DeriveBytes.Pbkdf2`, SHA-256, 600 000 iterations, 16-byte random salt,
    32-byte output).
  - Compare hashes with `CryptographicOperations.FixedTimeEquals`.
  - Use `RandomNumberGenerator` for tokens and salts.

---

## 7. API layer: Minimal APIs

- `Program.cs` uses an explicit `Program` class with `public static async Task Main`.
- Endpoints are grouped per feature in `Endpoints/<Feature>Endpoints.cs`, as a static class with an extension block:

```csharp
public static class UserEndpoints
{
    extension(WebApplication app)
    {
        public void MapUserEndpoints()
        {
            app.MapPost("/api/users", async (ICommandDispatcher dispatcher, CreateUserRequest request) =>
            {
                var command = new CreateUserCommand(request.Username, request.Password, request.Role, request.EmployeeNumber);
                var id = await dispatcher.DispatchAsync<CreateUserCommand, Guid>(command);
                return Results.Ok(id);
            })
            .RequireAuthorization();
        }
    }
}
```

- An endpoint does exactly three things:
  1. map the Shared **Request** to a **Command/Query**,
  2. dispatch it,
  3. map the result or exception to `Results.*`.

  It contains no business logic and does no data access.
- Every endpoint calls `.RequireAuthorization(...)` unless it is intentionally public.
- Enums are serialized as strings (`JsonStringEnumConverter` in `ConfigureHttpJsonOptions`).
- Endpoints that call external or slow operations take a `CancellationToken ct` parameter and pass it on.
- Routes are prefixed with `/api/` and follow REST conventions: `GET /api/users`, `PUT /api/users/{id}`.
- CORS: if the API is called from a browser on a different origin, configure a named CORS policy that allows only that
  origin. Otherwise, don't add CORS.

### Exception → HTTP mapping
Map exceptions the same way everywhere, preferably in one shared helper or exception handler:

| Exception | Result |
|---|---|
| `DomainException` | `400` `Results.ValidationProblem` / `Results.Problem` with the message (and `ParamName`) |
| `KeyNotFoundException` / not found | `404` `Results.NotFound()` |
| `ConcurrencyException` | `409` `Results.Conflict(new { message = ex.Message })` |
| `AuthenticationException` | `401` `Results.Unauthorized()` |
| anything else | `500` `Results.Problem()` **without** leaking `ex.Message` |

### External APIs (Refit)
- Each external API gets a Refit interface in `RefitInterfaces/I<System><Area>Api.cs`.
- Every method is `Async`-suffixed and takes `CancellationToken cancellationToken = default` as its **last** parameter.
- Register with `AddRefitClient<T>().ConfigureHttpClient(...)`. Base URL and auth headers come from configuration, not
  from code inside endpoints.

---

## 8. Shared project

- Holds only plain contracts: request/response records, DTOs and enums (`Enums/`).
- No logic and no package references.
- Response records that support editing carry `RowVersion`, so the client can send it back on update.

---

## 9. Configuration and secrets

- Secrets (connection strings with passwords, signing keys, API keys) MUST NOT be committed anywhere, including tests
  and `.http` files.
- For local development, store secrets with **.NET user-secrets**.
- `appsettings.json` holds non-secret defaults. It also lists every required key with an empty placeholder value, so
  the file documents what must be set.

---

## 10. Blazor client (if present)

- Pages are grouped by feature under `Pages/<Feature>/`. Reusable components go in `Shared/Components/`,
  icons in `Shared/Icons/`.
- Components with non-trivial logic use **code-behind**:
  - `X.razor` holds the markup,
  - `X.razor.cs` holds a `public partial class X`,
  - `X.razor.css` holds **scoped CSS**.
  - Small components may use an `@code` block.
- In code-behind, inject services with properties: `[Inject] private MyService MyService { get; set; } = null!;`.
- Component parameters are `[Parameter] public EventCallback OnSomething { get; set; }` and are named `On<Event>`.
  Event handler methods are named `Handle<Event>`.
- Talk to the API only through Refit interfaces in `RefitInterfaces/`, using request/response types from Shared.
- Client-side form validation uses DataAnnotations on `<Noun>Model` classes. This is for UX only; the domain stays the
  source of truth.
- Cross-page state lives in small scoped state services, not in static fields.
- Wrap API calls from the UI in `try/catch`, and show the user a friendly message on failure.

---

## 11. Testing

### Structure
- Use one test project per layer (`MyApp.<Layer>.Tests`) with a folder structure that mirrors the production project.
- Use xUnit v3 with `[Fact]` and `[Theory]` + `[InlineData]`.
- Mock domain/application interfaces with Moq. Don't mock the `DbContext`.

### Naming
`MethodUnderTest_Given_Condition_Then_ExpectedOutcome`

```
CreateUser_Given_ValidData_Then_CreatesUser
SetPassword_Given_PasswordIsTooShort_Then_ThrowDomainException
CreateUser_Given_NoToken_Then_ReturnsStatus401
```

### Body
- Always mark the phases with `// Arrange`, `// Act`, `// Assert`. Use `// Act & Assert` for `Assert.Throws`.
- Group related assertions with `Assert.Multiple(() => { ... })`.

```csharp
[Theory]
[InlineData("")]
[InlineData("   ")]
public void Update_Given_EmptyUsername_Then_ThrowDomainException(string invalidUsername)
{
    // Arrange
    var user = User.CreateUser("ValidUsername", new PasswordHash("hash", "salt"), UserRole.User, 1);

    // Act & Assert
    Assert.Throws<DomainException>(() => user.Update(invalidUsername, UserRole.Admin));
}
```

### What to test
- **Domain**: every invariant, both the valid path and each invalid path.
- **Application**: command handler behaviour, with repositories and factories mocked.
- **API (integration)**: real HTTP through a `WebApplicationFactory<Program>` subclass. Override services in
  `ConfigureTestServices`.
  - Tests MUST be isolated: each test class cleans up the data it created.
  - If the solution has a client with Refit interfaces, call the API through the same interface in tests.
- Every protected endpoint gets at least a success test and an unauthenticated (`401`) test.
  Endpoints restricted to a role also get a wrong-role (`403`) test.

---

## 12. Deviations in kelp

This standard came from single-service projects. kelp is a set of microservices, so where microservices practice
disagrees with the sections above, kelp follows that practice, and every such case is listed here with its reason.
The sections above still apply to the inside of each service.

Decided in [How much of the coding standards each service follows](https://github.com/MDahlmann/kelp/issues/9) unless noted.

### Solution and projects
- One `Kelp.slnx` at the root with a folder per service: `src/Trips`, `src/Catches`, `src/Feed`, `src/Conditions`,
  `src/Bff`, `src/Gateway`, `src/Client`, `src/ServiceDefaults`.
- **Trips, Catches and Feed** follow §2 in full (`Kelp.<X>.Domain / .Application / .Infrastructure / .API`).
  `Kelp.<X>.Contracts` replaces `Shared` and follows §8's rules. Only the Blazor client and the BFF reference a
  Contracts project.
- **Conditions** is one thin project (`Kelp.Conditions`). It has no database and no Contracts project. Its endpoint
  calls a `ConditionsLookup` service that uses Refit to Open-Meteo and the Dapr state-store cache. There are no commands,
  dispatchers or repositories, because there is no data to protect.
- **Gateway** (`Kelp.Gateway`) has no layers: YARP config, the Feed hub with its `feed-entry-upserted` relay, and the
  Blazor client's static files, so the browser talks to one origin. **Bff** (`Kelp.Bff`) is a thin Minimal API with no
  layers. Both were decided in [How the browser reaches the services](https://github.com/MDahlmann/kelp/issues/8).

### Boundaries between services
- A project MUST NOT reference another service's projects, Contracts included. Each service keeps its own copy of the
  event, Conditions and response records it reads. A renamed field fails silently, so check copies against the event
  table in [Dapr building blocks and event contracts](https://github.com/MDahlmann/kelp/issues/7).
- Exceptions: `Kelp.Client` and `Kelp.Bff` reference the backends' `Kelp.<X>.Contracts` (ADR 0003), and
  `Kelp.Gateway` references `Kelp.Client` only to serve its files. The gateway uses no Client types and sets
  `DisableTransitiveProjectReferences`, so the Client's Contracts never reach it. `Kelp.AppHost` (and its tests)
  orchestrates every service, so it sits outside them all and may reference any app project.
- `Kelp.ServiceDefaults` is the only project shared by services. It holds **technical plumbing only**, never contracts,
  domain types or event types:
  - `ICurrentAngler` and the `X-Angler-Id` middleware,
  - the header-forwarding `DelegatingHandler`,
  - the shared `IExceptionHandler`,
  - Dapr and JSON setup (string enums),
  - the `OutboxMessage` entity, the outbox helper and the `OutboxPublisher` background service.
- In a layered service only API and Infrastructure reference `ServiceDefaults`; Domain, Application and Contracts
  never do. Of the unlayered projects, Conditions, Bff and Gateway may, because they are ASP.NET hosts, and
  `Kelp.Client` never does, because it runs in the browser.

### Exceptions → HTTP (replaces the single-helper wording in §7)
- Exception types stay in their own service: `DomainException` in Domain, and `ConcurrencyException`,
  `ForbiddenException` (403) and `ConflictException` (409) in Application.
- `ServiceDefaults` provides one `IExceptionHandler` with ProblemDetails. It maps `KeyNotFoundException` to 404 and
  anything unmapped to 500 without the message. Each service registers its own types and their status codes in
  `Program.cs`, e.g. `AddKelpProblemDetails(map => map.Add<DomainException>(400).Add<ForbiddenException>(403)...)`.

### Pub/sub inside a layered service
- **Subscriptions are endpoints**, in `API/Endpoints/<Feature>SubscriptionEndpoints.cs`. A subscription maps the
  incoming event record (the service's own copy, in `API/Events/`) to a command, dispatches it, and returns `SUCCESS`
  or `RETRY`. A `KeyNotFoundException` (for example Conditions arriving before their Feed entry) means `RETRY`.
- **Outbox writes go through the aggregate's repository.** A synchronous `AddToOutbox(event)` adds the row to the same
  `DbContext`, and the same repository's `SaveChangesAsync()` commits the entity and the event together. Outgoing
  event records live in `Application/<Feature>/`. ([ADR 0002](docs/adr/0002-hand-rolled-ef-core-outbox-instead-of-dapr-outbox.md))
- **Calls to other services** go through Application interfaces named `I<Thing>Lookup` (`IConditionsLookup`,
  `ITripsLookup`), implemented in Infrastructure with Refit over Dapr. The handler makes any fallback visible, e.g.
  Catches reads `IKnownTripRepository` first and calls `ITripsLookup` only on a miss.

### Identity and auth
- No JWT or refresh tokens. Services trust the `X-Angler-Id` header ([ADR 0001](docs/adr/0001-trusted-angler-header-instead-of-jwt-login.md)).
- Only the API project reads `ICurrentAngler`. Endpoints pass the Angler id into the command
  (`StartTripCommand(Guid AnglerId, ...)`), so Application never touches HTTP.

### Concurrency
- No `RowVersion` yet, because nothing is edited. It is reconsidered when editing arrives, together with the per-Trip/Catch
  `Version` on update/delete events.

### Tests
Decided in [Testing scope per service under the deadline](https://github.com/MDahlmann/kelp/issues/12). Test
projects follow §11 and are named `Kelp.<X>.<Layer>.Tests`.

- **Which projects exist** (replaces §11's "one test project per layer"):
  - Trips, Catches, Feed: `Domain.Tests`, `Application.Tests` and `API.Tests`. There is no `Infrastructure.Tests`,
    because API tests against a real database already exercise EF config, `AddToOutbox` and the Refit wiring.
  - `Kelp.Conditions.Tests`: `ConditionsLookup` (Open-Meteo faked, cache hit and miss) and its endpoint.
  - `Kelp.ServiceDefaults.Tests`: the `X-Angler-Id` middleware, the exception handler mapping and `OutboxPublisher`.
  - `Kelp.Bff.Tests`: Trip Detail composition and every failure rule (404, 503, `catchesUnavailable`, 401/403 passed
    through), with the Trips and Catches Refit clients mocked.
  - `Kelp.Architecture.Tests`: parses every `.csproj` and fails on a cross-service `ProjectReference` (only
    Client/Bff → `Kelp.<X>.Contracts` and Gateway → `Kelp.Client` are allowed), on Domain, Application, Contracts or
    `Kelp.Client` referencing `ServiceDefaults`, or on a layer referencing a layer of its own service that §2 forbids (Contracts standing in for Shared).
  - `Kelp.AppHost.Tests`: **one** Aspire end-to-end smoke test through the gateway (start Trip → log Catch → Trip
    Detail → Feed), tagged `[Trait("Category","E2E")]`. It is dropped if ADR 0004's gate falls back to `dapr run -f`.
  - `Kelp.Gateway.Tests`: the Feed hub (`401` without `access_token`) and the `feed-entry-upserted` relay to
    connected clients, through `WebApplicationFactory` and a SignalR test client. YARP forwarding is covered by the
    E2E smoke test.
  - `Kelp.Client.Tests`: plain xUnit (no bUnit) over the client's logic outside Razor: the Feed state (upsert,
    ordering, reconnect merge), the selected-Angler state, the `X-Angler-Id` handler and the Conditions display text.
    Razor pages and markup have no tests. They are verified by running the app.
    (Amended by [Spec: kelp fishing-trip logger](https://github.com/MDahlmann/kelp/issues/15).)
- **API tests run without a sidecar.** Replace `DaprClient` in `ConfigureTestServices`, disable the `OutboxPublisher`
  and assert the outbox row. POST CloudEvent JSON straight to subscription endpoints. Mock the `I<Thing>Lookup`s.
- **Database**: Testcontainers Postgres, one container per test project, reset with Respawn after each test class.
  Never EF InMemory or SQLite, because idempotency relies on real unique constraints.
- **Subscription endpoints** have no Angler header, so instead of 401 tests they get SUCCESS, duplicate-is-SUCCESS
  and RETRY tests. Own-Trip rules get 403 tests.
- **Golden event samples**: one JSON file per event in `contracts/events/`. The publisher's tests assert that its record
  serialises to the sample, and each subscriber's tests assert that the sample deserialises into its own copy.
- **CI** runs every test on each PR except `Category=E2E`.
