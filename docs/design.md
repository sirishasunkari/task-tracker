# Design: Task Tracker

## Problem
A small to-do API with a simple web page. Users create tasks, rename them, mark them done and delete them. It is the first lab: the goal is a clean, layered service that can be deployed and measured, not features.

## Requirements
- Functional: list tasks, create a task, complete a task, update the title and/or status, delete a task.
- Non-functional: p95 latency under 200 ms at 50 requests per second; no secrets in code; one-command deploy; cost under ₹1000 a month.

## Scale estimate
| Item | Number | How |
|---|---|---|
| Users | about 100 | Personal and demo use |
| Peak requests per second | about 50 | Load test target, not real traffic |
| Read/write ratio | about 4:1 | The list is read after every change |
| Data per year | under 10 MB | 10k rows × about 300 bytes |
| First thing to break at 10x | `GET /tasks` returns every row, with no paging | List size and payload grow with every row |

## API
| Method and route | Request | Success | Errors |
|---|---|---|---|
| GET `/tasks` | none | 200, list | none |
| POST `/tasks` | `{ "title": "..." }` | 201, task, `Location` header | 400 |
| PUT `/tasks/{id}/complete` | none | 200, task | 404 |
| PATCH `/tasks/{id}` | `{ "title"?, "isCompleted"? }` | 200, task | 400, 404 |
| DELETE `/tasks/{id}` | none | 204 | 404 |

## Data model
`dbo.Tasks`: `Id INT IDENTITY PRIMARY KEY`, `Title NVARCHAR(200) NOT NULL`, `IsCompleted BIT NOT NULL DEFAULT 0`, `CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()`.

## Options
| | Option A: Minimal API, SQL in handlers | Option B: Controllers → Service → Repository |
|---|---|---|
| Summary | Each endpoint is a lambda in `Program.cs` that runs SQL | Each layer has one job, wired by DI |
| Pros | Least code; fast to start | Testable without a DB; clear place for rules; easy to grow |
| Cons | Rules, HTTP and SQL mixed; hard to unit test | More files for a small app |
| Cost | Same | Same |

**Chosen:** B, because the lab's point is to practise the structure real services use and to unit test the rules without a database. See [ADR 0001](adr/0001-layered-controllers.md).

## Architecture
```mermaid
flowchart LR
    Client[Browser / curl] --> C[TasksController] --> S[TaskService] --> R[SqlTaskRepository] --> DB[(Azure SQL / LocalDB)]
```

## Failure modes
| What fails | What users see | Mitigation |
|---|---|---|
| Database paused or slow (serverless cold start) | First request is slow or times out | Retry on transient errors; min capacity or keep-alive if needed |
| Bad input (empty or long title) | 400 with a clear message | Validation in `TaskService` |
| Missing task id | 404 | Repository returns null or false; controller maps to 404 |
| Connection string missing | App fails at startup | Fail fast in `Program.cs` |
