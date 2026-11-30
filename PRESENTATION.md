# Expense Tracker: presentation

This document covers my thought process: what I built and why, the decisions and trade-offs behind it, and how I
tested it. Setup, demo accounts and the API reference are in the [README](README.md). The Generative AI exercise is
in [GENAI.md](GENAI.md).

---

## How I approached the exercise

1. **Requirements first.** I listed every requirement from the exercise and the recruiter's email, including the
   hard constraints: no Entity Framework, Dapper or Mediator; TDD; `GENAI.md` at the root; one public repository; no
   symlinks. That list became the table in [section 2](#2-requirements-and-where-they-are-met).
2. **A domain small enough to finish well, with real rules.** Personal expenses involve ownership, money, dates and
   a monthly summary. I wrote the user story and the business rules before any code.
3. **Priorities.** Mandatory requirements first. Then extras that make the project easy to review and run: the
   monthly summary, Docker Compose, CI and a `.http` file. Roles were the first item I would cut if time ran short,
   and I cut them.
4. **Backend from the inside out, in TDD slices.** Domain, then Application, then Infrastructure against a real
   PostgreSQL, then the API. Each slice was a commit of failing tests followed by the code that made them pass:
   users and login first, then expenses, then the month filter and the summary.
5. **Frontend on top of a tested core.** The auth service, interceptor and guards came first, test first; then the
   pages.
6. **Make it runnable by anyone.** One `docker compose up --build` with demo data, a CI pipeline and the README.
7. **Review and harden.** An independent review of the finished repository found real issues. I fixed them, test
   first wherever a test could catch the problem, and a second review found one more
   ([section 7](#7-pre-submission-review)).
8. **The GenAI exercise for real.** I ran the prompt in a fresh AI session, reviewed the output, proved its bugs with
   failing tests and fixed them ([GENAI.md](GENAI.md)).
9. **Final check as a reviewer would do it.** I cloned the repository from scratch, started it on an empty database
   and walked through every screen, at 360 px too, with the browser console open.

Throughout, an AI assistant was my pair programmer, while I set the direction, approved each step and made every
commit ([section 8](#8-how-i-used-ai)).

---

## 1. The product

### User story

> *As someone who wants to get their finances in order, I want to record my expenses (description, amount, date and
> category) and then see, correct and delete them, so I know where my money goes. Only I can see and change my
> expenses.*

Split into smaller stories:

| # | Story | API | Screen |
|---|-------|-----|--------|
| US-1 | Create my account with email, name and password | `POST /api/users` | Register |
| US-2 | Log in and log out | `POST /api/auth/login` | Login, header |
| US-3 | See my expenses one month at a time, newest first, paged | `GET /api/expenses?month=` | Expense list |
| US-4 | Add an expense | `POST /api/expenses` | Expense form |
| US-5 | Correct an expense | `PUT /api/expenses/{id}` | Expense form |
| US-6 | Delete an expense, after confirming | `DELETE /api/expenses/{id}` | Confirmation dialog |
| US-7 | See how much I spent in the month, in total and per category | `GET /api/expenses/summary` | Summary panel |

Scope decisions: one kind of user (no roles), a fixed category catalog and a single, unnamed currency.

### Acceptance criteria

Each criterion is checked by at least one automated test:

| Given / when / then | Tests |
|---------------------|-------|
| **Given** I enter an amount of 0, **when** I save, **then** the amount field shows the error and nothing is saved | `ExpenseTests` (domain), `Create_WithInvalidData_Returns400WithErrorsPerField` (API), `expense-form.page.spec.ts` |
| **Given** I am logged in as A, **when** I read, change or delete one of B's expenses, **then** I get 404 and B's expense is untouched | `GetById_WithAnotherUsersExpense_Returns404`, `Update_WithAnotherUsersExpense_Returns404AndChangesNothing`, `Delete_WithAnotherUsersExpense_Returns404AndKeepsIt`, `AnotherUserCannotReadChangeOrDeleteTheExpense` (real PostgreSQL) |
| **Given** an email is already registered, **when** someone registers it again with different casing, **then** they get 409 | `Register_WithEmailAlreadyInUse_Returns409WithErrorCode`, `RegisteringTheSameEmailTwiceIsRejectedByTheDatabaseConstraint` |
| **Given** I am not logged in, **when** I call `/api/expenses`, **then** I get 401 | `List_WithoutToken_Returns401` |
| **Given** the expense I want to edit fails to load, **then** the form stays hidden and I can retry | `expense-form.page.spec.ts` |
| **Given** too many login attempts from one IP within a minute, **then** I get 429 with `Retry-After` | `Login_AfterTooManyAttempts_Returns429WithRetryAfterAndErrorCode` |
| **Given** a name, email or description with a control character (U+0000 included), **then** that field gets a validation error, never a 500 | `Create_WithControlCharacterInDisplayName_ReturnsDisplayNameInvalid`, `Create_WithControlCharacterInDescription_ReturnsDescriptionInvalid`, `RegisteringWithANullCharacterIsAValidationErrorNotAServerError` (real PostgreSQL) |

---

## 2. Requirements and where they are met

| Requirement | Where it is met |
|-------------|-----------------|
| .NET / C# with ASP.NET MVC or Web API | .NET 10 (LTS), ASP.NET Core Web API with controllers |
| Clean Architecture | Four projects, dependencies pointing inwards ([section 3](#3-architecture)) |
| TDD | Failing-test commits followed by implementation commits ([section 5](#5-testing-and-tdd)) |
| No Entity Framework, Dapper or Mediator | Hand-written, parameterized SQL with Npgsql. Controllers call application services directly |
| A table with a primary key and at least two fields, plus a users table | `expenses` (id plus 7 columns) and `users`, plus a `categories` catalog |
| CRUD with proper verbs, parameters and status codes | GET, POST, PUT and DELETE. Responses: 200, 201 with `Location`, 204, 400, 401, 404, 409 and 429 |
| A second API: create a user, log in, endpoints with and without authorization | `POST /api/users` and `POST /api/auth/login`. `GET /api/users/me` needs a token; `GET /api/categories` is public |
| Data layer with the CRUD operations | Repositories in `ExpenseTracker.Infrastructure` |
| Business layer with every rule and validation, independent of the data layer and the API | `ExpenseTracker.Domain` and `ExpenseTracker.Application`, which reference no NuGet packages |
| Tests for the data, business and API layers | One test project per layer: 218 backend tests, plus 95 frontend tests |
| Frontend with a framework, responsive, with the CRUD and a clean structure | Angular 22 and Angular Material, usable from 360 px ([section 6](#6-frontend-angular-22)) |
| README with setup instructions; sample data and demo credentials | [README](README.md). Demo data is seeded on startup |
| No warnings in the browser console | Checked before submission |
| `GENAI.md` at the root | [GENAI.md](GENAI.md) |
| Presentation with the reasoning and the user story | This document |

---

## 3. Architecture

The diagram and the project table are in the [README](README.md#architecture). The responsibilities:

- **Domain:** `User`, `Expense` and `Category`, with every business rule. Entities are created and changed only
  through `Create` and `Update`, which validate and return a `Result`, so an invalid expense cannot exist in memory.
  `Restore` rebuilds an entity from stored data.
- **Application:** one service per use case group (`UserService`, `AuthService`, `ExpenseService`,
  `CategoryService`) and the ports it needs (`IExpenseRepository`, `IPasswordHasher`, `ITokenGenerator`, ...).
  This layer handles ownership, checks that the category exists, parses the month and validates paging.
- **Infrastructure:** the adapters: SQL repositories, the schema script, demo data, PBKDF2 hashing and JWT issuing.
- **Api:** thin controllers that translate HTTP into a use case and a `Result` into a status code or problem details.
  `Program.cs` is the only place that references Infrastructure.

Simplifications I chose on purpose, because each extra layer of indirection has to pay for itself in an app this size:

- no interface per use case;
- no mediator (it was not allowed anyway);
- no separate API contract types: controllers accept and return the Application's request and response records.

### One request end to end: `PUT /api/expenses/{id}`

1. The JWT middleware validates the token. The fallback authorization policy rejects any request without a valid one.
2. `ExpensesController.Update` reads the user id from the `sub` claim and calls `ExpenseService.UpdateAsync`.
3. The service loads the expense with `GetByIdAsync(id, ownerId)`. A missing expense and another user's expense look
   the same, so both answer 404.
4. `Expense.Update` applies the domain rules. The service adds the "category exists" check and returns **every**
   error at once, so the form can mark every invalid field in one round trip.
5. The repository runs `UPDATE ... WHERE id = @id AND user_id = @user_id`, so ownership is enforced in SQL too.
6. The controller maps the `Result` to a response: 200 with the expense, 400 with errors per field, or 404.

---

## 4. Decisions and trade-offs

### Backend and data

| Decision | Why | Trade-off |
|----------|-----|-----------|
| .NET 10 LTS | Support for .NET 8 and .NET 9 ended on 10 November 2026 | None for a new project |
| PostgreSQL 18, plain SQL with Npgsql | No ORM was allowed. Plain SQL keeps every query visible and reviewable | Columns are mapped by hand. Repository tests against a real PostgreSQL catch mapping mistakes |
| `Result` and `Error` instead of exceptions for expected failures | What can fail is part of each method's signature. Exceptions are kept for bugs and infrastructure failures, which return a generic 500 problem details | A little more code in each service |
| Errors as RFC 9457 problem details | One error format for every endpoint: `errors` lists the problems per field, and `code` is stable for clients | — |
| Another user's expense answers **404**, not 403 | It does not reveal that the expense exists | — |
| UUID v7 generated by the application | Ids are time-ordered, which keeps the primary key index efficient, and they exist before the insert | 16 bytes instead of 4 or 8 |
| Categories in a table with fixed ids | The foreign key guarantees integrity, and the frontend gets the list from the API instead of repeating it | Managing categories (an admin role) is out of scope |
| Money as `numeric(12,2)` ↔ `decimal`, at most 2 decimals | Exact arithmetic: 0.10 + 0.20 is exactly 0.30 | — |
| "No future dates" is judged against the date in UTC+14, the most advanced time zone | No user, in any time zone, gets their local "today" rejected. The alternative, trusting a time zone sent by the client, is easy to fake | Users behind UTC+14 can enter a date up to one day ahead of their local date (two in UTC−12) |
| Month filters use a half-open range (`>= first day AND < first day of next month`) | The last day of the month is always included, and the query can use the `(user_id, expense_date)` index | — |
| The page and its total are read in one `REPEATABLE READ` transaction | Both statements see the same snapshot, so "4 expenses" never appears next to 3 rows. A concurrency test proves it | The transaction only runs reads (it does not declare `READ ONLY`), so it can never fail with a serialization error |
| Application request and response records double as the API contract | Fewer mapping layers | A change in Application reaches the HTTP contract. I would split them for a public or versioned API |
| `User.Create` receives the hash function | The Domain validates the plain password (8 to 128 characters) before it is hashed, without depending on the hasher, and the entity only ever holds the hash | An unusual signature. Alternatives: a `Password` value object, or validating in the Application layer |

### Security

| Decision | Why | Trade-off |
|----------|-----|-----------|
| Fallback authorization policy | Secure by default: a new endpoint needs an explicit `[AllowAnonymous]` to be public | — |
| Login returns one generic error and hashes a dummy password when the email is unknown | Neither the message nor the response time reveals whether an email exists | — |
| Registration answers **409** when the email is taken | Clear feedback for the person signing up | It reveals that the email exists. Rate limiting slows down enumeration; the full fix is an email-verification flow that always answers the same way |
| Login and registration share one rate limit per client IP (10 per minute) with the built-in limiter. Behind nginx, the client IP is the last `X-Forwarded-For` entry, which nginx appends | Every attempt computes a PBKDF2 hash, which is expensive, and passwords cannot be guessed at full speed | The limiter is in-memory, which is fine for one instance; several instances need a shared store or a gateway. The API accepts `X-Forwarded-For` from any peer: safe in Docker Compose, where only nginx can reach the API, but a deployment where the API is directly reachable must list its known proxies |
| The JWT lives in `sessionStorage` and lasts 60 minutes; logout is local | Simple and same-origin. The token is never sent to other hosts | JavaScript can read it (XSS risk), and a token taken before logout stays valid until it expires. Alternatives: an httpOnly cookie with CSRF protection, or short-lived tokens with refresh and server-side revocation |

### Known gaps, left out on purpose

| Gap | Why it is acceptable here | What I would do next |
|-----|---------------------------|----------------------|
| The schema comes from one idempotent script run on startup | One table set, no history to migrate | Versioned migrations (DbUp or Flyway), run as a deployment step and not by every instance |
| The demo seed is not one transaction | It is idempotent per account and only runs for the demo | Wrap it in a transaction |
| No optimistic concurrency: the last write wins | One person edits their own expenses, so conflicts are rare | A `version` column exposed as an `ETag`, with `If-Match` and a 412 response. It changes the API contract, so it is out of scope |

---

## 5. Testing and TDD

| Project | Tests | Covers | How |
|---------|-------|--------|-----|
| `Domain.Tests` | 69 | `Result`, `User` and `Expense` rules | Pure unit tests. The current time is a parameter |
| `Application.Tests` | 60 | Use cases: ownership, category checks, paging, month parsing, login | In-memory fakes for the ports, `FakeTimeProvider` |
| `Infrastructure.Tests` | 40 | SQL, constraints, schema, demo seed, hashing, JWT and snapshot consistency | Real PostgreSQL 18 with Testcontainers |
| `Api.Tests` | 49 | HTTP contract: status codes, problem details, authentication and rate limiting, plus 7 full-stack tests | `WebApplicationFactory` with the in-memory repositories. The full-stack tests use the production composition and a real PostgreSQL |
| Frontend (Vitest) | 95 | Auth service, interceptor, guards, API services, pages and helpers | Angular `TestBed`, `HttpTestingController` |

### TDD in the git history

Each slice started with a commit of failing tests (`test: add failing tests for ...`), followed by the code that made
them pass (`feat:` or `fix:`):

| Slice | Red | Green |
|-------|-----|-------|
| `Result` and `User` rules | `ace9d06` | `4969d1d` |
| User repository, schema, hashing and JWT | `dc9c870` | `b63f950` |
| Registration, login and current-user endpoints | `31a1bcc` | `0d30d38` |
| `Expense` rules | `12866c9` | `352e6fa` |
| Expense use cases (CRUD, ownership, paging) | `408adf8` | `2503d3e` |
| Expense and category repositories | `ba0010f` | `45eb23c` |
| Expense endpoints | `b0d805d` | `9cf967e` |
| Demo data seeding | `06ddfb5` | `f73601c` |
| Month filter and monthly summary: Application, SQL and API | `e73e81b`, `7ad2a9d`, `6b250a4` | `a1cf74d`, `a0f4e1c`, `1807026` |
| Frontend: auth service, interceptor and guards | `7151223` | `e3fa750` |
| Frontend: mapping problem details to form fields | `8a59229` | `10a6487` |
| Frontend: API services | `3ffdeea` | `bf766b0` |
| Frontend: month helpers | `ad59016` | `d7e8914` |
| Pre-submission fixes | see [section 7](#7-pre-submission-review) | |

What the history does **not** show cleanly. I chose to leave it as it is rather than rewrite it:

- `ace9d06` contains the solution scaffold together with the first failing tests.
- `dc9c870` was amended by mistake and has a garbled message. It contains the registration and login use cases
  together with their tests, so for that slice red and green cannot be separated. It also contains the failing
  Infrastructure tests whose implementation is `b63f950`.
- `8a59229` holds failing tests and throwing stubs, but it repeats the previous commit's message.
  `770886f` holds the failing rate-limiting tests, but it repeats the message of `02909f5`.
- For the UI pages (login, register, shell, list, form and summary: `2ea01aa`, `56e4d3b`, `aee9e52` and `68df2f7`),
  the tests were written in the same commit as the component, not before it.
- `0c86d2a` combines the README, a UI polish and the failing test for the edit-form bug (fixed in `98c9ee6`).
- `a77842a`, the full-stack tests, passed on their first run. They are integration tests that guard the composition
  and changed no production code.

---

## 6. Frontend (Angular 22)

- **Standalone and zoneless:** no NgModules and no zone.js (zoneless is the default in Angular 22). All 9
  components use `OnPush`.
- **State in signals:** the session is a signal in `AuthService`, and derived state uses `computed`. On the list
  page, `linkedSignal` resets the page to 1 whenever the month changes, and `toSignal` and `toObservable` bridge the
  HTTP calls.
- **The URL holds the state:** the selected month is a query parameter, bound to an `input()` through
  `withComponentInputBinding`, so reloading, going back or sharing the link keeps the month.
- **Routing:** lazy routes with `loadComponent`, plus functional guards (`authGuard`, `guestGuard`). After logging in,
  the return URL is accepted only if it is an internal path, which prevents open redirects.
- **HTTP:** a functional interceptor adds the token only to `/api/` calls. If a call made with a token gets 401,
  the session ends and the user goes back to the login page.
- **Forms:** typed reactive forms. Client-side validation is for convenience; the real rules live in the backend,
  and `applyServerErrors` puts each problem details error next to its field.
- **UI:** Angular Material 3 with Material Symbols. The list is a table on desktop and cards on phones
  (`BreakpointObserver`). The list and the edit form show loading and error states with a retry, the list has an
  empty state, and deleting asks for confirmation.
- **Tooling:** strict TypeScript with `strictTemplates`, and Vitest.

---

## 7. Pre-submission review

A review of the finished repository raised about a dozen points. Seven were real issues, and I fixed them test first
wherever a test could catch the problem. The rest were trade-offs, documented in [section 4](#4-decisions-and-trade-offs),
or minor details. A second review of those fixes found one more (row 8): the same bug I had documented in the
generated task API in [GENAI.md](GENAI.md) also existed here.

| # | Issue | Fix | Commits |
|---|-------|-----|---------|
| 1 | If loading an expense for editing failed, the form still appeared with defaults, and saving it could overwrite an expense the user never saw | Hide the form and offer a retry | `0c86d2a` → `98c9ee6` |
| 2 | `?month=9999-12` caused a 500 (`DateOnly` overflow) | Months limited to 1900-01 through 2999-12, the same range in the API and the frontend; anything outside gets 400 | `0fb9644` → `7d0c27d` |
| 3 | "No future dates" compared against the UTC date, so users east of UTC could have their local "today" rejected | Compare against the date in UTC+14 | `ab55a1d` → `02909f5` |
| 4 | Docker published ports 8080 and 5432 on every network interface | Bind them to `127.0.0.1` | `7d0c27d` |
| 5 | Login and registration had no attempt limit | Rate limiting per IP, 429 with `Retry-After` | `770886f` → `2b49b8c` |
| 6 | No test went through the production composition and a real database | Three full-stack tests with Testcontainers | `a77842a` |
| 7 | The page and its total came from two separate snapshots | One `REPEATABLE READ` transaction, proven by a concurrency test | `77e71db` → `3df9bb2` |
| 8 | A U+0000 character in a name, an email or a description reached PostgreSQL, which cannot store it, and the request ended in a 500, even on the public login | The Domain rejects control characters; the login answers such an email as invalid credentials without querying | `75fe70a` → `dcdf94b` |

---

## 8. How I used AI

I built this project with Claude Code as a pair programmer: it helped me plan, draft tests and code, and review.
I set the rules and kept control:

- I decided the requirements, the scope and every trade-off in this document.
- I approved each step before it started, and I reviewed every diff.
- I made every commit myself; the assistant had no permission to commit.
- I ran the app myself, and I approved each phase only after seeing its evidence (test output, a working screen).

Tests and checks in the running app caught real mistakes in generated code. Three examples:

- A `[Produces("application/json")]` attribute silently changed the content type of error responses.
- An `add_header` inside an nginx `location` dropped the security headers inherited from the server block.
- A test passed without checking the 201 status it was meant to verify.

[GENAI.md](GENAI.md) has the separate exercise: a prompt for a task management API and a review of what the AI
generated.

---

## 9. Next steps

- Refresh tokens with server-side revocation, or an httpOnly cookie session.
- Optimistic concurrency with `ETag` and `If-Match`.
- Versioned migrations.
- Roles, so an admin can manage categories.
- CSV import and export.
- End-to-end UI tests (Playwright).
- Health checks, structured logging and OpenTelemetry.
- Several currencies.

---

## 10. Demo script (about 5 minutes)

1. `docker compose up --build`, then open http://localhost:8080.
2. Create an account and log in.
3. Add an expense with an invalid amount to show the validation, correct it and save it.
4. Edit the expense, then delete it after the confirmation.
5. Log in as `ana.demo@example.com`: change months and look at the summary per category.
6. From `ExpenseTracker.Api.http` (with `@baseUrl` set to `http://localhost:8080` when running in Docker): an invalid
   expense (400, one error per field) and a call without a token (401). Another user's expense answering 404 is shown
   by `AnotherUserCannotReadChangeOrDeleteTheExpense`, which runs against a real database.
7. Run the tests and walk through the red → green commits and the CI.
