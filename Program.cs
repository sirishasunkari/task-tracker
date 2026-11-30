using System.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = builder.Configuration.GetConnectionString("TaskTracker")
    ?? throw new InvalidOperationException("Connection string 'TaskTracker' is missing.");

app.MapGet("/", () =>
{
    var message = "New Task Tracker API is running.";
    return message;
});

app.MapGet("/tasks", async () =>
{
    var tasks = new List<TaskItem>();

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    await using var command = new SqlCommand(
        "SELECT Id, Title, IsCompleted, CreatedAtUtc FROM dbo.Tasks ORDER BY Id", connection);
    await using var reader = await command.ExecuteReaderAsync();

    while (await reader.ReadAsync())
    {
        tasks.Add(new TaskItem(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetBoolean(2),
            reader.GetDateTime(3)));
    }

    return tasks;
});

app.Run();

record TaskItem(int Id, string Title, bool IsCompleted, DateTime CreatedAtUtc);
