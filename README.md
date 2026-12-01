# Task Tracker

A small ASP.NET Core Web API (controllers) that adds, lists, edits, completes, and deletes tasks stored in SQL Server LocalDB, with a plain HTML page on top. It has no authentication and is meant for local learning only.

## Endpoints

| Method and path | What it does | Responses |
| --- | --- | --- |
| `GET /` | Health message | 200 |
| `GET /tasks` | List all tasks | 200 |
| `POST /tasks` | Add a task from `{"title":"..."}` | 201 with a `Location` header, or 400 if the title is missing, blank, or longer than 200 characters |
| `PUT /tasks/{id}/complete` | Mark a task complete | 200, or 404 if the id does not exist |
| `PATCH /tasks/{id}` | Change the title and/or status from `{"title":"...","isCompleted":true}`; fields not sent stay the same | 200, 400 if nothing is sent or the title is blank or longer than 200 characters, or 404 if the id does not exist |
| `DELETE /tasks/{id}` | Delete a task | 204, or 404 if the id does not exist |
| `GET /index.html` | Simple UI that calls the endpoints above | 200 |

SQL values are always passed as parameters (`@title`, `@id`, `@isCompleted`), never joined into the SQL text.

## Architecture

The code is split into three layers. Each layer only talks to the one below it.

```text
Browser / PowerShell
        |  HTTP
        v
Controllers/TasksController.cs   API layer: routes, binds JSON, maps results to status codes
        |
        v
Services/TaskService.cs          Business layer: validation and rules, no HTTP and no SQL
        |
        v
Data/ITaskRepository.cs          Data layer contract
Data/SqlTaskRepository.cs        SQL implementation (Microsoft.Data.SqlClient, parameterized)
        |
        v
SQL Server LocalDB (TaskTracker database, dbo.Tasks table)
```

| Layer | Knows about | Does not know about | Why |
| --- | --- | --- | --- |
| Controllers | HTTP, status codes, `TaskService` | SQL | Keeps HTTP concerns in one place |
| Services | Rules, `ITaskRepository` | HTTP, SQL | Rules can be unit-tested with a fake repository |
| Data | SQL, `SqlConnection` | HTTP, rules | The database can change without touching the rules |

`Program.cs` is the composition root: it registers the layers in dependency injection (`AddControllers`, `AddSingleton<ITaskRepository>`, `AddScoped<TaskService>`) and maps the controllers with `MapControllers`.

The service returns a `TaskResult` (`Success`, `Invalid`, `NotFound`) instead of HTTP types. `TasksController.ToActionResult` turns it into 200/201/204, 400, or 404.

## Design and decisions

- [docs/design.md](docs/design.md): requirements, scale estimate, options and failure modes.
- [docs/adr/](docs/adr/): one record per key decision (layers, ADO.NET over EF Core, result type over exceptions).
- [LAB.md](LAB.md): lab progress by phase, results and open items.

## Files and responsibilities

| File | Responsibility |
| --- | --- |
| `Program.cs` | Register services, map controllers, serve static files, and start the server |
| `Controllers\TasksController.cs` | `/tasks` endpoints |
| `Controllers\HomeController.cs` | `GET /` health message |
| `Services\TaskService.cs` | Title validation and task rules |
| `Services\TaskResult.cs` | Service outcome (`Success`, `Invalid`, `NotFound`) |
| `Data\ITaskRepository.cs` | Data access contract |
| `Data\SqlTaskRepository.cs` | Parameterized SQL against `dbo.Tasks` |
| `Models\TaskItem.cs` | `TaskItem` record and `TaskLimits.MaxTitleLength` (200, matches the SQL column) |
| `Models\TaskRequests.cs` | `CreateTaskRequest` and `UpdateTaskRequest` request bodies |
| `wwwroot\index.html` | Simple UI to add, list, and complete tasks |
| `sql\01-create-tasks.sql` | Create the `dbo.Tasks` table |
| `TaskTracker.csproj` | Target .NET 10 and reference `Microsoft.Data.SqlClient` |
| `Properties\launchSettings.json` | Local HTTP launch profile |
| `appsettings.json` | Non-sensitive logging and host settings |
| `appsettings.Development.json` | Local LocalDB connection string (Windows authentication, no password) |
| `NuGet.Config` | Restrict restores to the local package cache |
| `.github\workflows\build.yml` | CI: restore, build, and format check on every push and pull request |
| `AGENTS.md` | Conventions for AI coding agents working in this repo |

## Prerequisites

- .NET 10 SDK.
- PowerShell.
- SQL Server LocalDB and `sqlcmd`.
- For debugging, the VS Code C# extension or C# Dev Kit.

## Database setup

The database is SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) with a database named `TaskTracker`. `sql\01-create-tasks.sql` creates the `dbo.Tasks` table and is safe to run again.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('TaskTracker') IS NULL CREATE DATABASE TaskTracker"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d TaskTracker -i .\sql\01-create-tasks.sql
```

The API reads `ConnectionStrings:TaskTracker` from `appsettings.Development.json` and uses Windows authentication, so no password is stored. The app refuses to start if the setting is missing.

## Run locally

From the repository root:

```powershell
dotnet restore .\TaskTracker.csproj --configfile .\NuGet.Config
dotnet run --project .\TaskTracker.csproj --no-restore --launch-profile http
```

`NuGet.Config` restores from the local package cache only. On a machine with internet access and an empty cache, restore once with `dotnet restore --source https://api.nuget.org/v3/index.json`. On a machine where nuget.org is blocked, download the `.nupkg` files into a local folder and restore with `--source <folder> --source $env:USERPROFILE\.nuget\packages`.

The launch profile uses `http://localhost:5193`. If that port is busy, pick another with `--urls`.

## Run in GitHub Codespaces

`.devcontainer/` builds a cloud dev machine with .NET 10, Azure CLI, azd and a SQL Server container. The `TaskTracker` database and table are created on startup.

1. On GitHub, open **Code → Codespaces → Create codespace on main** (2-core machine).
2. Wait for the setup to finish (it restores packages once).
3. Run `dotnet run --project TaskTracker.csproj --no-restore --launch-profile http`, then open the forwarded port 5193 and go to `/index.html`.

In the codespace the connection string comes from the `ConnectionStrings__TaskTracker` environment variable in `.devcontainer/docker-compose.yml`. The SQL password is generated randomly on first start into `.devcontainer/.env`, which git ignores, so no password is stored in the repository.

## Try it

Open `http://localhost:5193/index.html`, or use PowerShell:

```powershell
Invoke-RestMethod -Uri 'http://localhost:5193/tasks'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks' -Method Post -ContentType 'application/json' -Body '{"title":"Learn SQL"}'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1/complete' -Method Put
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1' -Method Patch -ContentType 'application/json' -Body '{"isCompleted":false}'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1' -Method Delete
```

Check the data directly:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d TaskTracker -Q "SELECT * FROM dbo.Tasks"
```

## Debug one request

1. Open `Controllers\TasksController.cs` and put a breakpoint on the first line of `Create`.
2. Press F5 and select the HTTP profile if prompted.
3. Add a task from the UI or with `Invoke-RestMethod`.
4. Step in (F11) to follow the request: `TasksController.Create` → `TaskService.CreateAsync` (validation) → `SqlTaskRepository.AddAsync` (SQL) → back to `ToActionResult` (201).

`Program.cs` runs once at startup. Controller actions run once per matching request.

## Verification

Checked on SDK 10.0.404. Build has zero warnings and errors, and `dotnet format --verify-no-changes` passes.

- [x] `GET /` returns 200.
- [x] `GET /tasks` returns 200 with the rows from `dbo.Tasks`.
- [x] `POST /tasks` with a valid title returns 201 with a `Location` header.
- [x] `POST /tasks` with a blank, missing, or 201-character title returns 400.
- [x] `PUT /tasks/{id}/complete` returns 200 for an existing task and 404 for a missing one.
- [x] `PATCH /tasks/{id}` changes only the fields sent, returns 400 for an empty body or a bad title, and 404 for a missing task.
- [x] `DELETE /tasks/{id}` returns 204 for an existing task and 404 for a missing one.
- [x] `GET /index.html` serves the UI.

## Safety and trade-offs

This is an unauthenticated, local-only API. Do not expose it publicly without adding authentication.

Generated output, secret-bearing files, and local planning files are ignored by `.gitignore`. Review staged changes before every commit; ignore rules alone are not a secrets check.

Data access uses plain ADO.NET instead of an ORM such as Entity Framework, so the SQL stays visible. There are no unit tests yet; `ITaskRepository` is the seam for adding them with a fake repository.

## References

- [Microsoft: Create web APIs with ASP.NET Core (controllers)](https://learn.microsoft.com/aspnet/core/web-api/?view=aspnetcore-10.0)
- [Microsoft: Dependency injection in ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection?view=aspnetcore-10.0)
- [Microsoft: Microsoft.Data.SqlClient](https://learn.microsoft.com/sql/connect/ado-net/introduction-microsoft-data-sqlclient-namespace)
