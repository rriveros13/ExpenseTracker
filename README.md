# Expense Tracker

A personal expense tracker: create an account, log in, and record, review, edit and delete your own expenses,
with a monthly summary per category. Nobody else can see your expenses.

- **Backend:** ASP.NET Core Web API on .NET 10, Clean Architecture, PostgreSQL 18 with plain parameterized SQL
  (Npgsql; no Entity Framework, Dapper or Mediator), JWT authentication.
- **Frontend:** Angular 22 (standalone, signals, zoneless) with Angular Material, responsive from 360 px.
- **Tests:** 218 backend tests (xUnit v3, Testcontainers PostgreSQL, WebApplicationFactory) and 95 frontend tests (Vitest).

The reasoning behind the design, the user story and the trade-offs are in **[PRESENTATION.md](PRESENTATION.md)**.
The Generative AI exercise is answered in **[GENAI.md](GENAI.md)**.

---

## Quick start (Docker)

Requirements: Docker Desktop (or Docker Engine with Compose v2).

```bash
docker compose up --build
```

Open **http://localhost:8080** and log in with a demo account:

| Email                   | Password         | Data                                      |
|-------------------------|------------------|-------------------------------------------|
| `ana.demo@example.com`  | `Demo-pass-2026` | 16 expenses across the last two months    |
| `beto.demo@example.com` | `Demo-pass-2026` | 5 expenses (shows that users are isolated) |

You can also create your own account from the login page.

> All credentials and keys in this repository (database password, JWT signing key, demo password) are **local demo
> values only**. In a real deployment they come from a secret store.

The stack has three containers:

| Service | What it runs | Port |
|---------|--------------|------|
| `db`    | PostgreSQL 18 | 5432 (exposed for local development) |
| `api`   | ASP.NET Core API, non-root user. Creates the schema and the demo data on startup | internal 8080 |
| `web`   | nginx serving the Angular build and proxying `/api` to the API (same origin, no CORS) | **8080** |

To stop it: `docker compose down` (add `-v` to also delete the database volume).

---

## Local development

Requirements: .NET 10 SDK, Node.js (22.22+, 24.15+ or 26+), Docker.

1. Start only the database:
   ```bash
   docker compose up -d db
   ```
2. Run the API (http://localhost:5080). It creates the schema and the demo data on startup:
   ```bash
   cd backend
   dotnet run --project src/ExpenseTracker.Api
   ```
   In Development the OpenAPI document is at http://localhost:5080/openapi/v1.json, and
   [`ExpenseTracker.Api.http`](backend/src/ExpenseTracker.Api/ExpenseTracker.Api.http) has ready-to-run requests
   for Visual Studio, VS Code or Rider.
3. Run the frontend (http://localhost:4200). `ng serve` proxies `/api` to the API:
   ```bash
   cd frontend
   npm ci
   npm start
   ```

The backend solution is `backend/ExpenseTracker.slnx` (Visual Studio 2026 / Rider; .NET 10 needs MSBuild 18).

## Running the tests

```bash
cd backend
dotnet test
```
Docker must be running: the Infrastructure tests and the full-stack API tests (HTTP → production composition →
real SQL) start a real PostgreSQL 18 container with Testcontainers.

```bash
cd frontend
npx ng test --watch=false
```

GitHub Actions ([`ci.yml`](.github/workflows/ci.yml)) runs both suites and the production build on every push.

---

## Architecture

```mermaid
flowchart LR
    SPA["Angular SPA"] -->|"/api (same origin)"| NGINX["nginx"]
    NGINX --> API["ExpenseTracker.Api<br/>controllers · JWT · ProblemDetails"]
    API --> APP["ExpenseTracker.Application<br/>use cases · ports"]
    APP --> DOM["ExpenseTracker.Domain<br/>entities · business rules"]
    INFRA["ExpenseTracker.Infrastructure<br/>Npgsql SQL · PBKDF2 · JWT"] --> APP
    INFRA --> PG[("PostgreSQL 18")]
    API -. "composition root only" .-> INFRA
```

Dependencies point inwards (Clean Architecture):

| Project | Responsibility | Depends on |
|---------|----------------|------------|
| `Domain` | `User`, `Expense`, `Category`; every business rule and validation; `Result`/`Error` | nothing (no NuGet packages) |
| `Application` | Use cases (`UserService`, `AuthService`, `ExpenseService`, `CategoryService`) and the ports they need (`IUserRepository`, `IExpenseRepository`, `IPasswordHasher`, `ITokenGenerator`, ...) | Domain only (no NuGet packages) |
| `Infrastructure` | Adapters: repositories with hand-written SQL, schema script, demo data, PBKDF2 hashing, JWT issuing | Application |
| `Api` | Thin controllers, authentication, error mapping to RFC 9457 problem details, composition root | Application (+ Infrastructure only to register it) |

```
backend/
  src/       ExpenseTracker.Domain · .Application · .Infrastructure · .Api
  tests/     one test project per layer
frontend/
  src/app/
    core/      auth (signal-based service, interceptor, guards), layout, API models
    shared/    form error helpers, confirmation dialog
    features/  auth (login, register) · expenses (list, form, summary, API services) · not-found
```

## API

All errors use `application/problem+json`. Validation errors list every invalid field under `errors`;
other errors carry a stable `code` (for example `users.email.already_in_use`).

| Method | Endpoint | Auth | Responses |
|--------|----------|------|-----------|
| POST | `/api/users` | public | 201, 400, 409 (email already registered) |
| POST | `/api/auth/login` | public | 200 (token + user), 400, 401 |
| GET | `/api/users/me` | token | 200, 401, 404 |
| GET | `/api/categories` | public | 200 |
| GET | `/api/expenses?month=yyyy-MM&page=1&pageSize=10` | token | 200 (paged, newest first), 400 |
| GET | `/api/expenses/summary?month=yyyy-MM` | token | 200 (total and per category; current month by default), 400 |
| GET | `/api/expenses/{id}` | token | 200, 404 |
| POST | `/api/expenses` | token | 201, 400 |
| PUT | `/api/expenses/{id}` | token | 200, 400, 404 |
| DELETE | `/api/expenses/{id}` | token | 204, 404 |

Every endpoint requires a valid token unless it is explicitly marked `[AllowAnonymous]` (fallback authorization
policy). Another user's expense always answers **404**, so its existence is never revealed.

### Business rules

| Rule | Where it is enforced |
|------|----------------------|
| Email valid, unique (case-insensitive), stored lower-case | Domain + unique constraint |
| Password 8–128 characters (length over complexity, NIST SP 800-63B) | Domain |
| Display name 1–100 characters, no control characters | Domain |
| Description 1–200 characters, trimmed, no control characters (PostgreSQL cannot store U+0000) | Domain |
| Amount > 0, at most 2 decimals, fits `numeric(12,2)` | Domain + `CHECK` constraint |
| Expense date required and not in the future: not later than the current date in UTC+14, the most advanced time zone, so every user's local "today" is valid | Domain |
| Category must exist in the catalog | Application + foreign key |
| Only the owner can read, change or delete an expense | Application + every SQL statement filters by `user_id` |
| Month filter is `yyyy-MM`; page size 1–50 | Application |

## Security notes

- Passwords are hashed with ASP.NET Core Identity's PBKDF2 `PasswordHasher` (only the hasher; no Identity stores, no EF).
- Login returns the same error for an unknown email and a wrong password, and hashes even when the email is unknown so
  response times do not reveal which emails exist.
- Login and registration share one rate limit per client IP (10 attempts per minute by default, configurable under
  `RateLimiting:Auth`); extra attempts get `429` with `Retry-After`. Behind nginx the client IP is the last
  `X-Forwarded-For` entry, which nginx appends. The API accepts that header from any peer, which is safe in Docker
  Compose because only nginx can reach the API (it publishes no port). A deployment where the API is directly
  reachable must list its proxies (`KnownProxies` / `KnownIPNetworks` in `ForwardedHeadersExtensions`).
- All SQL is parameterized. Registration relies on the unique constraint (`ON CONFLICT DO NOTHING`), so concurrent
  sign-ups with the same email cannot both succeed.
- JWT: HMAC-SHA256, 60-minute lifetime, issuer/audience/lifetime validated; invalid JWT settings stop the API at startup.
- The SPA keeps the token in `sessionStorage` (cleared when the tab closes) and only sends it to `/api` URLs.
  Trade-off: JavaScript can read it, so an XSS bug could steal it; an httpOnly cookie would avoid that but needs CSRF
  protection. Angular's template escaping is the main XSS defense here.
- The web container sends `X-Content-Type-Options`, `X-Frame-Options` and `Referrer-Policy` headers; the API runs as a
  non-root user.

## Known limitations and next steps

- Month filters accept 1900-01 to 2999-12 (the same range in the API and the frontend).
- The schema is created by one idempotent script on startup. Real schema evolution needs versioned migrations
  (DbUp, Flyway) and should not run from several instances at once.
- Demo accounts and their expenses are not written in one transaction; an interrupted seed can leave partial demo data.
- ASP.NET Core logs a DataProtection warning in the container (keys are not persisted). Nothing in this app relies on
  DataProtection (the JWT uses its own key), so it is harmless here.
- No refresh tokens, roles, password reset, optimistic concurrency, CSV import/export or end-to-end UI tests yet.
- A single, unnamed currency is assumed.
