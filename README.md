# Task Tracker

## Current checkpoint: an empty API

This is a learning project for tracing a request through a C# application. The current implementation has one endpoint and no task operations, SQL connection, UI, authentication, or Azure deployment.

The eventual tracker will add, list, and complete practice tasks stored in SQL. Those features belong to later checkpoints.

## Request flow

```text
Browser or PowerShell
        |
     GET /
        |
Kestrel receives the HTTP request
        |
ASP.NET Core matches the endpoint
        |
The handler in Program.cs returns a message
        |
HTTP 200 with a plain-text response
```

## Files and responsibilities

| File | Responsibility |
| --- | --- |
| `Program.cs` | Configure the application, register the endpoint, and start the server |
| `TaskTracker.csproj` | Target .NET 10 with nullable checking and implicit imports |
| `Properties\launchSettings.json` | Define the local HTTP launch profile |
| `appsettings.json` | Set non-sensitive logging and host settings |
| `NuGet.Config` | Restrict restores to the local package cache |
| `.gitignore` | Exclude generated output and sensitive local files |
| `sql\01-create-tasks.sql` | Create the `dbo.Tasks` table |

## Prerequisites

- Installed .NET 10 SDK.
- PowerShell.
- For interactive debugging, the VS Code C# extension or C# Dev Kit. No extension installation is performed by this project.

This checkpoint has no third-party package references. SQL-driver availability is a separate prerequisite for the database checkpoint.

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

The original starter passed cache-only restore, build with zero warnings and errors, formatting verification, and the HTTP checks below with SDK 10.0.404. The temporary verification server was stopped. The learner confirmed request debugging, changed the message to the response shown above, and reported completing the response-change exercise.

- [x] Cache-only restore and build succeed.
- [x] `GET /` returns HTTP 200 and the expected message.
- [x] `GET /missing` returns HTTP 404.
- [x] A matching request hits the handler breakpoint.
- [x] The learner changes the message and verifies the browser response.

## Safety and trade-offs

This is an unauthenticated, local-only endpoint. Do not expose it publicly. No private data, passwords, tokens, or real task records are needed.

Generated output, secret-bearing files, and local planning files are ignored. Review actual staged changes before any future commit or push; ignore rules alone are not a secrets check.

One application and one endpoint deliberately keep the request path visible. Databases, caching, queues, cloud identity, deployment, and performance experiments are deferred until the corresponding checkpoint.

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

The API reads the connection string `ConnectionStrings:TaskTracker` from `appsettings.Development.json` and uses Windows authentication, so no password is stored. It uses the `System.Data.SqlClient` package because the newer `Microsoft.Data.SqlClient` was not available in the local package cache; the code is the same apart from the package and `using` line.

```powershell
Invoke-RestMethod -Uri 'http://localhost:5193/tasks'
```
