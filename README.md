# Task Tracker

A small ASP.NET Core Minimal API that adds, lists, and completes tasks stored in SQL Server LocalDB, with a plain HTML page on top. It has no authentication and is meant for local learning only.

## Endpoints

| Method and path | What it does | Responses |
| --- | --- | --- |
| `GET /` | Health message | 200 |
| `GET /tasks` | List all tasks | 200 |
| `POST /tasks` | Add a task from `{"title":"..."}` | 201, or 400 if the title is missing, blank, or longer than 200 characters |
| `PUT /tasks/{id}/complete` | Mark a task complete | 200, or 404 if the id does not exist |
| `PATCH /tasks/{id}` | Change the title and/or status from `{"title":"...","isCompleted":true}`; fields not sent stay the same | 200, 400 if nothing is sent or the title is blank or longer than 200 characters, or 404 if the id does not exist |
| `DELETE /tasks/{id}` | Delete a task | 204, or 404 if the id does not exist |
| `GET /index.html` | Simple UI that calls the endpoints above | 200 |

SQL values are always passed as parameters (`@title`, `@id`), never joined into the SQL text.

## Request flow

```text
Browser or PowerShell
        |
  GET/POST/PUT/PATCH/DELETE /tasks
        |
Kestrel receives the HTTP request
        |
ASP.NET Core matches the endpoint
        |
The handler in Program.cs opens a SqlConnection and runs a parameterized command
        |
SQL Server LocalDB (TaskTracker database, dbo.Tasks table)
        |
HTTP response with JSON
```

## Files and responsibilities

| File | Responsibility |
| --- | --- |
| `Program.cs` | Configure the application, register the endpoints, and start the server |
| `wwwroot\index.html` | Simple UI to add, list, and complete tasks |
| `TaskTracker.csproj` | Target .NET 10 and reference `Microsoft.Data.SqlClient` |
| `Properties\launchSettings.json` | Define the local HTTP launch profile |
| `appsettings.json` | Set non-sensitive logging and host settings |
| `appsettings.Development.json` | Local LocalDB connection string (Windows authentication, no password) |
| `NuGet.Config` | Restrict restores to the local package cache |
| `.gitignore` | Exclude generated output and sensitive local files |
| `sql\01-create-tasks.sql` | Create the `dbo.Tasks` table |

## Prerequisites

- Installed .NET 10 SDK.
- PowerShell.
- SQL Server LocalDB and `sqlcmd`.
- For interactive debugging, the VS Code C# extension or C# Dev Kit. No extension installation is performed by this project.

## Run locally

From the repository root:

```powershell
dotnet restore .\TaskTracker.csproj --configfile .\NuGet.Config
dotnet run --project .\TaskTracker.csproj --no-restore --launch-profile http
```

The launch profile uses `http://localhost:5193`. If another application already uses that port, leave it alone and choose another port with `--urls`; do not terminate an unrelated process.

In another PowerShell terminal:

```powershell
Invoke-RestMethod -Uri 'http://localhost:5193/'
```

Expected response:

```text
New Task Tracker API is running.
```

Stop your own foreground run with Ctrl+C before starting a debugger session on the same port.

## Debug one request

1. Open this project folder in VS Code and open `Program.cs`.
2. Put a breakpoint on `return message;` inside the handler.
3. Start the C# project with F5; select the TaskTracker project and HTTP profile if prompted.
4. Request `http://localhost:5193/`.
5. Inspect `message` in Locals and inspect the call stack.
6. Continue execution. The browser waits while execution is paused at the breakpoint.
7. Request the same URL again and observe that the handler executes again.

`CreateBuilder` and `Build` execute during startup. `MapGet` registers the endpoint during startup; it does not execute the handler then. The handler body executes for each matching request. `Run` starts the host and keeps it running until stopped.

## Small learning experiments

- Change the message, restart your own app, and verify the response changed.
- Request `/missing`. Expect HTTP 404 because no matching endpoint exists.
- Observe that an unmatched URL does not enter the root handler.
- Restart the app and distinguish startup execution from request execution.

These are routing and debugging exercises, not task persistence tests.

## Verification

Checked on SDK 10.0.404 with a cache-only restore. Build has zero warnings and errors, and formatting verification passes.

- [x] `GET /` returns 200.
- [x] `GET /tasks` returns 200 with the rows from `dbo.Tasks`.
- [x] `POST /tasks` with a valid title returns 201 with a `Location` header.
- [x] `POST /tasks` with a blank, missing, or 201-character title returns 400.
- [x] `PUT /tasks/{id}/complete` returns 200 for an existing task and 404 for a missing one.
- [x] `PATCH /tasks/{id}` changes only the fields sent, returns 400 for an empty body or a bad title, and 404 for a missing task.
- [x] `DELETE /tasks/{id}` returns 204 for an existing task and 404 for a missing one.
- [x] `GET /index.html` serves the UI.

## Safety and trade-offs

This is an unauthenticated, local-only API. Do not expose it publicly. No private data, passwords, tokens, or real task records are needed.

Generated output, secret-bearing files, and local planning files are ignored. Review actual staged changes before any future commit or push; ignore rules alone are not a secrets check.

All code lives in `Program.cs` to keep the request path visible. A larger app would move SQL access into a repository class. Caching, queues, cloud identity, and deployment are out of scope.

## References

Created from the installed .NET SDK `dotnet new web` template and adapted with a breakpoint-friendly handler. The reference pattern is Microsoft's `WebApplication.CreateBuilder`, `Build`, `MapGet`, and `Run` minimal API sequence; no external repository was copied into this project.

- [Microsoft: minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-10.0)
- [Microsoft: Kestrel web server](https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel?view=aspnetcore-10.0)

## Database setup

The database is SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) with a database named `TaskTracker`. `sql\01-create-tasks.sql` creates the `dbo.Tasks` table and is safe to run again.

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('TaskTracker') IS NULL CREATE DATABASE TaskTracker"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d TaskTracker -i .\sql\01-create-tasks.sql
```

The API reads the connection string `ConnectionStrings:TaskTracker` from `appsettings.Development.json` and uses Windows authentication, so no password is stored. It uses the `Microsoft.Data.SqlClient` package.

```powershell
Invoke-RestMethod -Uri 'http://localhost:5193/tasks'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks' -Method Post -ContentType 'application/json' -Body '{"title":"Learn SQL"}'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1/complete' -Method Put
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1' -Method Patch -ContentType 'application/json' -Body '{"isCompleted":false}'
Invoke-RestMethod -Uri 'http://localhost:5193/tasks/1' -Method Delete
```

Or open `http://localhost:5193/index.html` in a browser.
