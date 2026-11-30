# Generative AI exercise: a task management API

The exercise: write the prompt you would give an AI tool to generate a RESTful API for task management (tasks with
title, description, status and due date, each belonging to a user), show what it produced, and explain how you
validated it, what you corrected and how you handled edge cases, authentication and validation.

I did not write this from memory. I ran the prompt below for real, reviewed what came back, proved the problems I
found with failing tests and fixed them.

- **Tool:** Claude Code with Claude Opus 5.5, in a **new session** started in an empty folder, with no access to
  this repository or to any earlier conversation. Besides the prompt, the session received a single line of
  background: *"Standalone exercise started in an empty folder (`C:\dev\genai-tasks-experiment`). There is no other
  project or prior conversation behind it; the prompt above is the complete request."*
- **Date:** 30 November 2026.
- The generated project lives outside this repository. This document quotes the representative parts and every
  change I made.

---

## 1. The prompt

```text
You are a senior .NET engineer. Generate a small but production-minded RESTful API for task management.

## Context
- Stack: .NET 10, ASP.NET Core Web API with controllers, PostgreSQL via Npgsql with plain parameterized SQL.
- Do NOT use Entity Framework, Dapper or MediatR.
- A basic User model already exists (Guid Id, Email, DisplayName). Requests are authenticated with JWT bearer
  tokens and the current user's id is in the "sub" claim. Registration and login are out of scope.

## Domain
A task (name the entity TodoTask to avoid clashing with System.Threading.Tasks.Task) has:
id (Guid), owner user id, title, description, status, due_date, created_at, updated_at.
status is one of: todo, in_progress, done.

## Requirements
1. CRUD endpoints under /api/tasks: list (paged, optional status filter), get by id, create, replace (PUT), delete.
2. Every operation is scoped to the authenticated user. A user must never read or change another user's task.
3. Validation: title required (max 200 chars), description optional (max 2000), status must be a valid value,
   due_date is a date without time.
4. Use proper HTTP status codes and return errors as RFC 9457 problem details.
5. Structure the code in layers (Domain, Application, Infrastructure, Api) with dependencies pointing inwards.
6. Include the SQL that creates the tasks table, with sensible constraints and an index.
7. Include xUnit tests for the validation rules and for the ownership rule.

## Output
- First list your assumptions and any open questions.
- Then the file tree, then every file in full.
- Keep it compact and complete: no placeholder or TODO code.
```

### Why the prompt is built this way

| Choice | Reason |
|--------|--------|
| A role and "production-minded" | Sets the bar: validation, error handling and tests, not a tutorial sample |
| An explicit stack, plus what is **not** allowed | Without constraints, AI tools default to Entity Framework or MediatR. The output also becomes comparable with the main project |
| The existing context stated: users exist, the id is in `sub`, login is out of scope | Keeps the AI from inventing an authentication system and tells it exactly where the owner comes from |
| Ownership written as a rule ("must never read or change another user's task") | It is the most important security property, so it is a requirement, not an implied detail |
| The entity name `TodoTask` given up front | Avoids a known trap: a class named `Task` clashes with `System.Threading.Tasks.Task` in every async signature |
| Concrete validation limits and a fixed list of status values | They can be tested. "Validate the input" cannot |
| Problem details and layering required | A uniform error contract and a structure I can review layer by layer |
| Tests required for validation **and** ownership | The output arrives with executable evidence, and I can see what the AI considered worth testing |
| **Assumptions and open questions first** | Makes the AI's own decisions visible, so I can accept or reject each one instead of finding it buried in the code |
| "No placeholder or TODO code" | Rules out stubs that look finished |
| Some edge cases left open **on purpose**: past due dates, page size limits, an owner sent in the body, concurrency, deleted users | These are exactly what a reviewer must check, so I wanted to see what the AI would decide on its own |

---

## 2. What the AI produced

A complete solution: four layers plus two test projects, the SQL schema, a README and a written answer listing its
12 assumptions and 7 open questions.

```text
db/                      000_users.sql (reference) · 001_create_tasks.sql
src/
  TaskManagement.Domain          TodoTask, TodoTaskStatus, User
  TaskManagement.Application     TodoTaskService, TodoTaskValidator, ITodoTaskRepository, Result/Error, DTOs
  TaskManagement.Infrastructure  NpgsqlTodoTaskRepository (parameterized SQL)
  TaskManagement.Api             TasksController, JWT bearer, problem details
tests/
  TaskManagement.UnitTests         53 tests: validation and ownership (in-memory repository)
  TaskManagement.IntegrationTests  22 tests: the real API against PostgreSQL 18 (Testcontainers)
```

Some of its stated assumptions: JSON in snake_case; another user's task answers 404, not 403; the owner always
comes from the token, and an `owner_id` in the body is ignored; `PUT` requires every field and never creates a task;
`due_date` must be exactly `yyyy-MM-dd`; past due dates are allowed ("an overdue task is still valid"); pages hold
1 to 100 items.

Representative samples, unchanged from the generated code:

**The table: constraints mirror the validation rules**

```sql
CREATE TABLE IF NOT EXISTS tasks (
    id          uuid        PRIMARY KEY,
    owner_id    uuid        NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    title       text        NOT NULL,
    description text,
    status      text        NOT NULL,
    due_date    date,
    created_at  timestamptz NOT NULL,
    updated_at  timestamptz NOT NULL,
    CONSTRAINT tasks_title_not_blank CHECK (btrim(title) <> ''),
    CONSTRAINT tasks_title_length CHECK (char_length(title) <= 200),
    CONSTRAINT tasks_description_length CHECK (char_length(description) <= 2000),
    CONSTRAINT tasks_status_valid CHECK (status IN ('todo', 'in_progress', 'done')),
    CONSTRAINT tasks_updated_after_created CHECK (updated_at >= created_at)
);

CREATE INDEX IF NOT EXISTS ix_tasks_owner_id_created_at ON tasks (owner_id, created_at DESC, id DESC);
```

**Ownership enforced in SQL, not only in C#**

```csharp
public async Task<bool> DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
{
    await using var command = dataSource.CreateCommand("DELETE FROM tasks WHERE id = @id AND owner_id = @owner_id");
    command.Parameters.Add(new NpgsqlParameter<Guid>("id", id));
    command.Parameters.Add(new NpgsqlParameter<Guid>("owner_id", ownerId));

    return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
}
```

**Authentication: secure by default, and a token must identify a user**

```csharp
// Program.cs
builder.Services
    .AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// UserClaims.cs: JwtBearer OnTokenValidated hook
public static Task RejectTokensWithoutUserId(TokenValidatedContext context)
{
    if (context.Principal is null || !TryGetUserId(context.Principal, out _))
    {
        context.Fail("The token's 'sub' claim must be the user id (a GUID).");
    }

    return Task.CompletedTask;
}
```

**Strict date validation: a date, never a timestamp**

```csharp
if (DateOnly.TryParseExact(input.DueDate, DueDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
{
    dueDate = parsed;
}
else
{
    errors[nameof(TodoTaskInput.DueDate)] =
        [$"Due date must be a calendar date in the format {DueDateFormat}, without a time component."];
}
```

---

## 3. How I validated it

1. **Built it:** 0 warnings, with warnings treated as errors.
2. **Ran its tests:** 53 unit and 22 integration tests, all green. That proves the code does what its author
   expected; it says nothing about what the author did not think of.
3. **Read every file against a checklist:**

| Check | Result |
|-------|--------|
| Can a user read, change or delete another user's task? | ✅ Every statement filters on `owner_id`, and the owner comes only from `sub`. Another user's task answers 404, the same as a missing one |
| Can the owner be injected through the body? | ✅ The input record has no owner field, and a test proves that an `owner_id` sent in the body is ignored |
| Authentication | ✅ Fallback policy, and a token whose `sub` is not a GUID gets 401 |
| SQL injection | ✅ Every value is a parameter. Only fixed fragments, such as the optional status filter, are concatenated |
| Input validation | ✅ Lengths, exact status values, a strict date format, every error reported at once. ❌ Control characters ([finding 1](#finding-1-a-null-character-in-the-text-caused-a-500)) |
| Status codes and problem details | ✅ 201 with `Location`, 204, 400 with errors per field, 401, 404. ❌ Two inputs ended in 500 (findings 1 and 2) |
| Paging | ✅ Page of at least 1, page size from 1 to 100, `total_count`. ❌ The page and its total could disagree ([finding 3](#finding-3-the-page-and-its-total-could-disagree)) |
| Edge cases the prompt left open | ✅ Past due dates allowed, and documented. ❌ A deleted user was noticed but left as a 500 ([finding 2](#finding-2-a-deleted-users-token-caused-a-500)) |

4. **Proved each suspicion with a failing test before changing any code.** I wrote three tests (four cases)
   describing the correct behavior. All four failed against the generated code, in two runs out of two.

---

## 4. Findings and corrections

### Finding 1: a null character in the text caused a 500

`"title": "Pay\u0000rent"` passed validation, but PostgreSQL `text` cannot store U+0000:

```text
ERROR:  invalid byte sequence for encoding "UTF8": 0x00
```

The API answered **500** instead of 400, for the title and for the description. No test covered it, because nothing
in the requirements mentioned it: this is data the database rejects, not a business rule.

**Fix:** reject control characters during validation. The title must be a single line; the description keeps line
breaks and tabs.

```csharp
else if (title.Any(char.IsControl))
{
    // Includes U+0000, which PostgreSQL text cannot store (it used to surface as a 500).
    errors[nameof(TodoTaskInput.Title)] = ["Title must be a single line without control characters."];
}
...
private static bool IsForbiddenInDescription(char character) =>
    char.IsControl(character) && character is not ('\n' or '\r' or '\t');
```

I added unit tests for U+0000, BEL and a newline in the title, and for U+0000 and ESC in the description. Another
test checks that line breaks and tabs **are** still accepted in the description, which guards against
over-correcting.

The lesson went back to my own project: a second review of Expense Tracker, done after this document was written,
found the same gap in names, emails, descriptions and the login. I confirmed the 500 against the running app and
fixed it test first (`75fe70a` → `dcdf94b`).

### Finding 2: a deleted user's token caused a 500

A token is still valid after its user is deleted. Creating a task with it violates the `owner_id` foreign key, and
the API answered **500**. The AI had noticed this. Its open question 3 says: *"a user deleted while their token is
still valid gets a 500 on create (foreign-key violation)"*. Still, it shipped the 500. Spotting a problem and leaving
the system in that state is something a reviewer has to catch.

**Fix:** the repository turns that specific constraint violation into `false`, the service returns an
`Unauthorized` error, and the controller answers **401** with problem details. The token no longer identifies a
user, so it is treated like an invalid credential.

```csharp
try
{
    await command.ExecuteNonQueryAsync(cancellationToken);
    return true;
}
catch (PostgresException exception) when (exception is
    { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "tasks_owner_id_fkey" })
{
    // The owner in the token is not (or no longer) a user.
    return false;
}
```

My first version of the test only required "some 4xx, not 500", because the right status code was a decision still
to make. Once I chose 401, I made the test check for exactly that.

### Finding 3: the page and its total could disagree

The count and the page were sent together in one `NpgsqlBatch`, which looks atomic but is not. Under PostgreSQL's
default `READ COMMITTED` isolation, each statement in the batch takes its own snapshot, so a write committed between
them makes `total_count` disagree with the items: the UI would say "4 tasks" next to 3 rows.

**Evidence:** in a test, one client adds and deletes a task in a loop while another lists 500 times. There are
always fewer tasks than the page size, so every consistent page holds exactly `total_count` items. **122 and 162 of
the 500 listings were inconsistent** in two runs.

**Fix:** run both statements in one `REPEATABLE READ` transaction. It only reads, so it can never fail with a
serialization error.

```csharp
await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancellationToken);
await using var batch = new NpgsqlBatch(connection, transaction);
```

My own Expense Tracker had the same bug. A pre-submission review caught it there, and I fixed it the same way, test
first (commits `77e71db` and `3df9bb2`). It is easy to write and easy to miss, which is why concurrency has to be
tested, not assumed.

### Result

After the three fixes, **59 unit and 26 integration tests pass in three runs out of three**, with 0 warnings. The
diff against the generated code is small: 8 files changed (+82 / −16), plus the new test file.

---

## 5. What I accepted, and what I would still discuss

Decisions I accepted as they were:

- 404 instead of 403 for another user's task.
- The owner taken only from the token.
- UUID v7 ids.
- Timestamps truncated to microseconds, so responses match what PostgreSQL stores.
- Database constraints that mirror the validation.
- Past due dates allowed: an overdue task is still a task.
- A strict `yyyy-MM-dd` format.

Not bugs, but I would raise them in a code review:

- **Rules in three places.** Validation lives in an Application validator, the entity repeats it as guard
  exceptions, and the database repeats it as constraints. If they drift apart, an exception becomes a 500. I prefer
  the rules in the Domain, returning results, as in the main project.
- **`PUT` is last-write-wins.** Concurrent edits need `ETag` and `If-Match` (the AI raised this too).
- **`/health` does not check the database,** so it reports healthy while PostgreSQL is down.
- **Offset paging** slows down on long lists. Keyset paging fixes that if it ever matters.
- **No rate limiting.** It was out of scope here, but a production API needs it.

---

## 6. Takeaways

- **Precise prompts produce reviewable output.** Constraints, concrete limits and "assumptions first" gave me code
  I could check decision by decision.
- **Green tests from the AI are necessary, not sufficient.** They test the author's own assumptions. All three bugs
  sat where none of its tests looked: data the database rejects, state outside the request (a deleted user) and
  concurrency.
- **Prove first, then fix.** Every finding started as a failing test, the same red → green discipline as in the
  main project.
- **Read the AI's caveats as a to-do list.** It flagged the deleted-user 500 itself and still shipped it.

How I used AI to build the Expense Tracker itself is in
[PRESENTATION.md, section 8](PRESENTATION.md#8-how-i-used-ai).
