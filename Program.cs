using TaskTracker.Data;
using TaskTracker.Services;

// Composition root: register services (dependency injection) and the HTTP pipeline.
// Request path: TasksController (HTTP) -> TaskService (rules) -> SqlTaskRepository (SQL) -> dbo.Tasks.
var builder = WebApplication.CreateBuilder(args);

// Read the connection string at startup so a missing setting fails fast instead of on the first request.
// Locally it comes from appsettings.Development.json; in Azure it comes from an app setting.
var connectionString = builder.Configuration.GetConnectionString("TaskTracker")
    ?? throw new InvalidOperationException("Connection string 'TaskTracker' is missing.");

// AddControllers registers MVC (controller discovery, model binding, JSON formatting).
builder.Services.AddControllers();

// The repository only holds the connection string and opens a pooled connection per call, so one instance is safe to share.
builder.Services.AddSingleton<ITaskRepository>(new SqlTaskRepository(connectionString));

// Scoped: one TaskService per HTTP request.
builder.Services.AddScoped<TaskService>();

var app = builder.Build();

// Serves wwwroot\index.html (the simple UI).
app.UseStaticFiles();

// MapControllers turns the [Route]/[HttpGet]/[HttpPost]/... attributes into endpoints.
app.MapControllers();

app.Run();
