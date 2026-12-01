# Architecture and engineering decisions

## Dependency rules

```mermaid
flowchart LR
  Web[TaskFlow.Api] --> UseCases[TaskFlow.Application]
  Web --> Adapters[TaskFlow.Infrastructure]
  Adapters --> UseCases
  UseCases --> Core[TaskFlow.Domain]
  Adapters --> Core
  Adapters --> Store[(SQLite)]
  Browser[React client] --> Web
```

The dependency direction points toward business rules. The Domain project references only the .NET base libraries. Application references Domain and dependency-injection abstractions. Infrastructure references Application and Domain to implement their ports. API is the composition root; it wires the projects, translates HTTP to use-case requests, and owns authentication and transport concerns. The React app communicates through the HTTP contract and does not share server implementation details.

## SOLID in this solution

- **Single Responsibility:** controllers handle HTTP and mapping; application services implement one use case area; repositories handle persistence; the token service signs claims; the password service hashes and verifies secrets.
- **Open/Closed:** task and user use cases depend on repository and password ports. A new persistence or password adapter can be registered in the composition root without rewriting business rules. New task rules can be added to the application policy without changing EF Core queries.
- **Liskov Substitution:** infrastructure adapters honor the application contracts for cancellation, lookup, ownership, and save behavior. The same use cases are exercised with in-memory test doubles and SQLite integration tests.
- **Interface Segregation:** task storage, user storage, password hashing, and token issuance are separate contracts. Consumers request only the capability they need.
- **Dependency Inversion:** Application defines `ITaskRepository`, `IUserRepository`, and `IPasswordService`; Infrastructure implements them. API supplies the concrete registrations at startup.

The abstraction is intentionally limited to boundaries that need independent testing or replacement. The domain entities stay small and persistence-agnostic; there is no generic repository layer or framework abstraction around ordinary C# types.

## Request flow

1. ASP.NET Core validates the request shape and JWT authentication establishes the caller's identity.
2. A controller maps HTTP input to an Application request and derives the owner ID from the validated token claim.
3. An application service enforces business validation and calls an application-owned port.
4. An Infrastructure adapter applies the owner predicate in its query and persists the change with EF Core.
5. The controller maps a domain result into an explicit response contract. Errors become `ProblemDetails`; implementation details stay in logs.

Task IDs are globally unique, but that alone does not authorize access. Read, update, and delete repository queries include both task ID and authenticated user ID. Missing and non-owned tasks share the same `404` response. The API never binds owner identity from a task request body.

## Data and identity

- SQLite is the local relational store. Migrations are versioned in Infrastructure and applied at startup for the single-instance assessment deployment.
- A unique email index is the final duplicate-registration guard; the Application pre-check gives the normal case a clear result, and Infrastructure maps a concurrent unique-key race to the same conflict.
- Tasks have a required user foreign key and cascade on account deletion.
- Passwords use ASP.NET Core `PasswordHasher<UserAccount>`. The API issues HMAC-SHA256 JWT access tokens, validates issuer, audience, signature, and lifetime, and requires a 256-bit minimum signing key.
- The checked-in Development key exists only to make local assessment startup simple. Non-development deployments must inject a new secret through configuration.

## Validation and failure behavior

HTTP data annotations reject malformed request shapes early. Application rules repeat all business constraints so they remain effective outside MVC: title 3–120 characters, description up to 1000, defined task states, normalized unique email, name 2–80, and password 8–128 with a letter and digit. No owner ID or persistence-only field is accepted as writable input.

`ApiExceptionHandler` maps expected validation and duplicate-email exceptions to stable client responses. Unexpected failures get a generic 500 response and a structured server log entry. Authentication failures do not reveal whether an email exists.

## Tests and quality gates

- Application tests verify normalization, validation, password failure, task creation, ownership, and invalid states without external services.
- Infrastructure tests exercise actual SQLite constraints, search/status queries, and cross-account filters.
- API tests use `WebApplicationFactory` to cover unauthenticated access, registration/login/profile, duplicate email, task CRUD, and cross-account reads.
- `TreatWarningsAsErrors`, `.editorconfig`, `dotnet format`, Oxlint, Prettier, TypeScript's strict build, and GitHub Actions help keep changes reviewable.

## Deliberate scope limits

The project targets the assessment's single-user-per-account task workflow. List pagination, refresh tokens, role administration, rate limiting, email verification, and deployment infrastructure are natural next steps for a production service, but adding them here would obscure the requested CRUD, ownership, architecture, and test story. Browser access tokens use local storage for this demo; production browser sessions should consider a secure same-site cookie or a dedicated identity provider.
