# AGENTS.md

Guidance for AI coding agents (GitHub Copilot, Claude, Codex, and similar) working in this repository. Read `README.md` first for the endpoints and the architecture.

## Project

ASP.NET Core Web API on .NET 10 using controllers, with SQL Server LocalDB accessed through `Microsoft.Data.SqlClient` (plain ADO.NET, no ORM). It is a learning project: keep the code small and readable.

## Layout and layer rules

| Folder | Layer | May depend on | Must not contain |
| --- | --- | --- | --- |
| `Controllers\` | API | `Services`, `Models` | SQL, business rules |
| `Services\` | Business | `Data` (interfaces only), `Models` | HTTP types (`IActionResult`, status codes), SQL |
| `Data\` | Data access | `Models` | HTTP types, business rules |
| `Models\` | Shared records and constants | nothing | logic |

- `Program.cs` only registers services and maps controllers. Do not put endpoints there.
- Services return `TaskResult` (`Success`, `Invalid`, `NotFound`). Only `TasksController.ToActionResult` turns outcomes into HTTP status codes.
- Services depend on `ITaskRepository`, never on `SqlTaskRepository`.

## Adding an endpoint

1. Add a request record in `Models\` if the endpoint takes a body.
2. Add the SQL method to `ITaskRepository` and `SqlTaskRepository`.
3. Add the rule or validation to `TaskService`, returning a `TaskResult`.
4. Add a thin action to `TasksController` with the `[Http...]` attribute and route, using `ToActionResult`.
5. Update the endpoints table and the verification list in `README.md`.

## Conventions

- Always use SQL parameters (`command.Parameters.Add(...)`). Never build SQL from user input.
- Use `OUTPUT INSERTED...` to return changed rows in one round trip.
- Pass `null` to SQL as `DBNull.Value`.
- Keep `TaskLimits.MaxTitleLength` in sync with the `NVARCHAR` size in `sql\01-create-tasks.sql`.
- Pass `CancellationToken` from the controller down to every async SQL call.
- Use `///` XML docs on types and public methods. Add an inline comment only where the reason is not obvious from the code.
- Nullable reference types are enabled; keep the build at zero warnings.

## Build and check

```powershell
dotnet restore .\TaskTracker.csproj --configfile .\NuGet.Config
dotnet build .\TaskTracker.csproj --no-restore
dotnet format .\TaskTracker.csproj --verify-no-changes --no-restore
```

`NuGet.Config` restores from the local package cache only. If a package is missing from the cache, restore from a folder of `.nupkg` files with `--source <folder> --source $env:USERPROFILE\.nuget\packages`. Do not change `NuGet.Config` to add online feeds.

CI (`.github\workflows\build.yml`) runs restore, build, and the format check on every push and pull request.

## Testing changes

There is no unit test project yet. Verify manually against LocalDB:

- Run the app on a free port and call every changed endpoint, including its 400 and 404 cases.
- Only create, change, or delete rows that the test itself created. Do not modify existing rows.
- Do not stop processes you did not start (the developer may be debugging on port 5193).

## Safety

- Do not commit secrets. Connection strings with passwords must not be added to `appsettings*.json`; use Windows authentication locally and Managed Identity in Azure.
- The API has no authentication. Do not deploy it publicly without adding authentication.
- Do not force-push, rewrite history, or delete remote branches.
