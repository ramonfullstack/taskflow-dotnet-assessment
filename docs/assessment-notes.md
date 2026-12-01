# Assessment and presentation notes

## Informal user story

As an individual contributor managing several small commitments, I want one private place to capture a task, a due date, and its current status so that I can see what needs attention, make progress, and review what I have finished.

### Acceptance notes

- A signed-in person can create, list, read, update, complete, and delete tasks.
- A task has a title, optional description, status, and optional due date, and belongs to exactly one user.
- A person can only see or change their own tasks; anonymous requests to task routes receive `401`.
- Invalid fields receive a useful `400` response; unknown or non-owned task IDs receive `404`.
- The dashboard supports text search, status filters, progress totals, and overdue indicators.

## Architecture walkthrough

The API is the composition root and registers each layer through focused dependency-injection extensions. The HTTP layer depends on application use cases and infrastructure adapters. Application depends on the domain and defines ports such as `ITaskRepository` and `IUserRepository`; Infrastructure implements those ports with EF Core and SQLite. The domain has no dependency on API, EF Core, or React.

Authentication uses ASP.NET Core's password hasher and short-lived signed JWT access tokens. The API uses the authenticated name-identifier claim as the task owner ID and applies that owner filter in repository reads. SQLite stores both users and tasks, with a unique email index, a task-to-user foreign key, and a cascade delete rule.

EF Core migrations create and evolve the schema. At application startup, pending migrations are applied and a demo account with example tasks is seeded when the user table is empty. Task timestamps are persisted as UTC ticks because SQLite cannot translate a `DateTimeOffset` ordering expression directly.

## Suggested live demo (5–7 minutes)

1. State the user story and show the project structure.
2. Run the API and React app, sign in with the seeded account, and point out the pre-filled credentials in the UI.
3. Search for a task, filter by status, create one with a due date, edit it, mark it complete, then delete it.
4. In the OpenAPI document or an HTTP client, show the public health route, an unauthenticated `401`, and `POST /api/auth/login`.
5. Explain that every task lookup includes the caller's owner ID; mention the integration test that verifies one account cannot read another account's task.
6. Close with test coverage, migration history, and the GenAI review workflow below.

## GenAI prompt used to scaffold the API

> Create a .NET 10 C# task management REST API using Clean Architecture and test-first development. The domain has `TaskItem` (id, title, description, status, due date, owner user id, created/updated timestamps) and `UserAccount` (id, normalized unique email, display name, password hash). Keep Domain independent from ASP.NET Core, EF Core, and the API. Put use cases, validation, DTOs, and repository/password interfaces in Application. Implement SQLite persistence, EF Core mappings and migrations, and secure password hashing in Infrastructure. In the API, add controller endpoints for register, login, current user, and authenticated task CRUD; issue short-lived JWT bearer tokens; scope every task read/update/delete to the authenticated user's ID; return 404 for tasks not owned by the caller; and return ProblemDetails for validation failures. Validate title length, description length, email, and password. Add unit tests for application rules, repository tests against SQLite, and HTTP integration tests for auth and task CRUD. Include a seeded demo user and tasks, but never store plaintext passwords or production secrets. Generate small files with focused responsibilities, keep package versions aligned to .NET 10, and explain assumptions before using infrastructure-specific behavior.

## Representative implementation

The final repository owns this implementation; the following excerpt shows the application use case that validates data and delegates persistence through an interface:

```csharp
public async Task<TaskItem> CreateAsync(
    string userId,
    CreateTaskRequest request,
    CancellationToken cancellationToken)
{
    var (title, description) = Validate(
        request.Title, request.Description, request.Status);
    var item = new TaskItem(
        title, description, request.Status, request.DueDate, userId);

    await repository.AddAsync(item, cancellationToken);
    await repository.SaveChangesAsync(cancellationToken);
    return item;
}
```

## How AI output was evaluated and improved

- I treated generated code as a draft and checked every dependency boundary against the project references and the intended Clean Architecture direction.
- I wrote application behavior tests for trimming and title validation before implementing the task use case. I added SQLite repository tests and HTTP-level authentication/CRUD tests to check database behavior and actual status codes.
- The repository tests caught SQLite's unsupported `DateTimeOffset` ordering translation. I changed the EF Core mapping to persist UTC ticks, then reran the full suite.
- Integration tests verify anonymous access, registration, login, profile access, task creation/update/deletion, and isolation between two users.
- I reviewed package audit output and pinned the affected transitive dependencies to patched versions before accepting the restore.
- I removed any reliance on client-supplied owner IDs: task ownership always comes from the validated JWT claim. API validation is repeated in Application so non-HTTP callers still get the same business rules.
- Additional edge cases covered include duplicate emails, invalid email/password/name, missing records, blank optional descriptions, overlong fields, and invalid task status values.

## Useful follow-up review questions

- Where would you add pagination if task lists became large?
- How would you move from a local SQLite file to PostgreSQL without moving persistence concerns into the domain?
- What is the tradeoff between bearer-token storage in browser local storage and a secure, same-site cookie session?
- What additional policy would you add before allowing a public registration endpoint in a production deployment?
