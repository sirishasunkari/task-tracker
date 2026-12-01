# ADR 0001: Controllers with service and repository layers

- Status: Accepted
- Date: 2026-11-30

## Context
The first version used Minimal API handlers in `Program.cs` with SQL inside each handler. Adding PATCH and DELETE made the file mix HTTP, validation and SQL, and the rules could only be tested with a real database.

## Options considered
| Option | How it works | Pros | Cons |
|---|---|---|---|
| A. Keep Minimal API | Lambdas per route, SQL inline | Least code | Concerns mixed; no unit tests without a DB |
| B. Minimal API + service + repository | Lambdas call a service | Testable, still compact | Route groups grow messy as endpoints grow |
| C. Controllers + service + repository | `[ApiController]` classes call a service, which calls `ITaskRepository` | Matches most production .NET services; testable; clear layers | More files |

## Decision
Option C. `TasksController` handles HTTP only, `TaskService` holds the rules and returns a result, and `SqlTaskRepository` holds all SQL behind `ITaskRepository`. `Program.cs` only wires up dependency injection.

## Consequences
- Easier: unit testing the rules with a fake repository; adding endpoints in a known pattern (see `AGENTS.md`).
- Harder: more files and indirection for a small app.
- Revisit when: never for this lab; for a tiny single-endpoint function, Minimal API is fine.
