# API contract

Base URL for local development: `http://localhost:5229`. JSON uses camelCase property names. Enum values are strings. All timestamps are UTC ISO-8601 values; task due dates use `YYYY-MM-DD`.

## Authentication

### `POST /api/auth/register` — public

Request:

```json
{
  "email": "jane@example.com",
  "displayName": "Jane Doe",
  "password": "Example123"
}
```

Creates a user, persists an ASP.NET Core password hash, and returns `201 Created` with the same session shape as login. Email is trimmed and normalized to lowercase. Email must be valid and at most 254 characters; the name is trimmed and must contain 2–80 characters; password length is 8–128 and must contain at least one letter and one digit. Duplicate normalized emails return `409 Conflict`.

### `POST /api/auth/login` — public

Request: `{ "email": "jane@example.com", "password": "Example123" }`.

Returns `200 OK` with an access token, token type, expiration, and safe user profile. Unknown email and incorrect password both return `401 Unauthorized` with the same response shape.

### `GET /api/auth/me` — bearer token required

Returns the authenticated user's ID, normalized email, and display name. Invalid, expired, or missing bearer tokens return `401 Unauthorized`.

Session response:

```json
{
  "accessToken": "<signed JWT>",
  "tokenType": "Bearer",
  "expiresAt": "2026-12-01T19:00:00Z",
  "user": { "id": "<id>", "email": "jane@example.com", "displayName": "Jane Doe" }
}
```

## Tasks

Every `/api/tasks` route requires `Authorization: Bearer <accessToken>`. Ownership is assigned from the authenticated token; clients cannot select or change `userId`.

### Task resource

```json
{
  "id": "<guid>",
  "title": "Prepare release",
  "description": "Review the checklist",
  "status": "InProgress",
  "dueDate": "2026-12-04",
  "userId": "<authenticated-user-id>",
  "createdAt": "2026-12-01T18:00:00Z",
  "updatedAt": "2026-12-01T18:00:00Z"
}
```

### `GET /api/tasks`

Lists tasks belonging to the authenticated user. Optional query parameters:

- `status`: `Todo`, `InProgress`, or `Done`.
- `search`: text match against title and description, up to 120 characters.

Returns `200 OK` and an array, including an empty array when there are no matches.

### `GET /api/tasks/{id}`

Returns `200 OK` for an owned task, or `404 Not Found` when the ID is absent or belongs to another user.

### `POST /api/tasks`

Request fields: `title` (required, 3–120 characters), `description` (optional, up to 1000 characters), `status` (required enum), and `dueDate` (optional date). The authenticated account becomes the owner. Returns `201 Created`, a task body, and a `Location` header.

### `PUT /api/tasks/{id}`

Replaces the editable fields using the same request schema as create. Returns `200 OK`, or `404 Not Found` for an absent or non-owned ID.

### `DELETE /api/tasks/{id}`

Returns `204 No Content` on deletion, or `404 Not Found` for an absent or non-owned ID.

## Error contract

Application validation and duplicate-account errors use RFC 9457 `ProblemDetails` responses. Field validation includes an `errors` extension keyed by field. Malformed request DTOs use ASP.NET Core `ValidationProblemDetails`. Unexpected server errors return a generic message; exception details are written to the server log only.

```json
{
  "type": "about:blank",
  "title": "Validation failed",
  "status": 400,
  "detail": "Title must contain between 3 and 120 characters.",
  "instance": "/api/tasks",
  "errors": { "title": [ "Title must contain between 3 and 120 characters." ] }
}
```

| Status | Meaning |
| --- | --- |
| `201` | User or task created |
| `200` | Login, profile, list, read, or update succeeded |
| `204` | Task deleted |
| `400` | Request or business validation failed |
| `401` | Credentials invalid or bearer token missing/invalid/expired |
| `404` | Task missing or not owned by the caller |
| `409` | Normalized email is already registered |
| `500` | Unexpected server error; response does not expose exception internals |
