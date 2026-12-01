# ADR 0003: Result type for expected outcomes instead of exceptions

- Status: Accepted
- Date: 2026-11-30

## Context
The service layer must tell the controller about three expected outcomes: success, invalid input and not found. The service should not know about HTTP status codes.

## Options considered
| Option | How it works | Pros | Cons |
|---|---|---|---|
| A. Exceptions | Throw `ValidationException` / `NotFoundException`; middleware maps them | Short happy path | Exceptions for normal cases; hidden control flow; slower |
| B. Return `IActionResult` from the service | Service builds HTTP responses | No mapping code | Service is tied to HTTP; hard to reuse |
| C. Result type | Service returns `TaskResult(Outcome, Task?, Error?)`; controller maps it in one place | Explicit; testable; HTTP stays in the controller | A little mapping code |

## Decision
Option C. `TaskResult` with `TaskOutcome { Success, Invalid, NotFound }`; `TasksController.ToActionResult` maps it to 200/201/204, 400 or 404. Exceptions are kept for unexpected failures such as the database being down.

## Consequences
- Easier: unit tests assert on the outcome directly; one place decides status codes.
- Harder: every new outcome needs a case in `ToActionResult`.
- Revisit when: many services share the pattern; then use a shared generic `Result<T>`.
