# Taskflow

Taskflow is a small, full-stack task manager built for the .NET technical assessment. Signed-in users can create, search, update, complete, and delete their own tasks. The API enforces ownership on every task query.

## Tech stack

- .NET 10, ASP.NET Core Web API controllers, C#
- Clean Architecture with Domain, Application, Infrastructure, and API projects
- Entity Framework Core 10 with SQLite and versioned migrations
- JWT bearer authentication and ASP.NET Core password hashing
- React 19, TypeScript, and Vite
- xUnit unit and integration tests

## Run locally

Requirements: .NET 10 SDK, Node.js 24 or newer, and npm.

1. Restore and start the API from the repository root:

   ```powershell
   dotnet restore TaskFlow.slnx
   dotnet run --project src/TaskFlow.Api
   ```

   The launch profile serves the API at `http://localhost:5229` and applies any pending database migrations. The OpenAPI document is available at `http://localhost:5229/openapi/v1.json`; `GET /health` is the public health check.

2. In a second terminal, start the frontend:

   ```powershell
   cd client
   npm ci
   npm run dev
   ```

   Open the Vite URL printed in the terminal (normally `http://localhost:5173`). The frontend expects the API at `http://localhost:5229`. Override it with `VITE_API_URL` in a local `client/.env` file if needed.

3. Sign in with the seeded demo account:

   ```text
   Email:    demo@taskflow.app
   Password: TaskFlow123!
   ```

The API seeds three example tasks on the first run. The SQLite database is created in the API process working directory as `taskflow.db` and is excluded from Git.

## Tests and quality checks

Run from the repository root:

```powershell
dotnet test TaskFlow.slnx
cd client
npm ci
npm run lint
npm run format:check
npm run build
```

The .NET solution includes separate tests for application rules, the EF Core repository against SQLite, and HTTP endpoints through `WebApplicationFactory`. The frontend build runs TypeScript checks before bundling. GitHub Actions runs the same checks for pushes and pull requests.

## Architecture

```mermaid
flowchart LR
  UI[React client] --> API[ASP.NET Core API]
  API --> APP[Application use cases]
  API --> INFRA[Infrastructure adapters]
  APP --> DOMAIN[Domain model]
  INFRA --> APP
  INFRA --> DOMAIN
  INFRA --> DB[(SQLite)]
```

- **Domain** contains task and user entities with no dependency on the web stack or persistence provider.
- **Application** defines use cases, validation, and repository/password service ports.
- **Infrastructure** implements repository ports, password hashing, EF Core mappings, migrations, and demo seeding.
- **API** owns HTTP contracts, JWT issuance and validation, authorization, CORS, exception handling, and OpenAPI output.
- Each task query is scoped to the authenticated user's claim. A task owned by another account appears as `404`, avoiding a resource-existence leak.

## API overview

All task routes require `Authorization: Bearer <token>`.

| Method | Route | Purpose |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Create an account and return an access token |
| `POST` | `/api/auth/login` | Authenticate and return an access token |
| `GET` | `/api/auth/me` | Return the signed-in profile |
| `GET` | `/api/tasks?status=Todo&search=roadmap` | List the caller's tasks; status and search are optional |
| `GET` | `/api/tasks/{id}` | Read one owned task |
| `POST` | `/api/tasks` | Create a task |
| `PUT` | `/api/tasks/{id}` | Replace a task's editable fields |
| `DELETE` | `/api/tasks/{id}` | Delete a task |
| `GET` | `/health` | Public health probe |

Task fields are `id`, `title`, `description`, `status` (`Todo`, `InProgress`, or `Done`), `dueDate`, `userId`, `createdAt`, and `updatedAt`. Titles must contain 3–120 characters, descriptions are limited to 1000 characters, and passwords must contain at least 8 characters including a letter and a number. API validation failures use `ProblemDetails` responses.

## Configuration and security

`appsettings.Development.json` contains a clearly labeled local-only JWT signing key so the demo runs without setup. For any shared or deployed environment, set `Jwt__SigningKey` through an environment variable or secret store; use a random key of at least 32 bytes. Do not reuse the development value. Issuer, audience, and token lifetime are validated at startup. Passwords are stored as ASP.NET Core password hashes, never as plaintext. The seeded demo account is only for local evaluation.

The API allows the Vite origin `http://localhost:5173` by default. Set `Cors__AllowedOrigins__0` or update configuration for the deployed frontend origin.

## Assessment notes

See [docs/assessment-notes.md](docs/assessment-notes.md) for the user story, design walkthrough, GenAI prompt, representative implementation, and review notes about validating AI-generated suggestions.

See [docs/api-contract.md](docs/api-contract.md) for request schemas, response codes, validation rules, authentication, and ownership behavior.

See [docs/architecture.md](docs/architecture.md) for layer boundaries, SOLID decisions, request flow, security constraints, and deliberate scope choices.
