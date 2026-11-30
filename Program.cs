using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var connectionString = builder.Configuration.GetConnectionString("TaskTracker")
    ?? throw new InvalidOperationException("Connection string 'TaskTracker' is missing.");

const int MaxTitleLength = 200;

app.UseStaticFiles();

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
        tasks.Add(ReadTask(reader));
    }

    return tasks;
});

app.MapPost("/tasks", async (CreateTaskRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest("Title is required.");
    }

    if (request.Title.Length > MaxTitleLength)
    {
        return Results.BadRequest($"Title must be {MaxTitleLength} characters or fewer.");
    }

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    await using var command = new SqlCommand(
        "INSERT INTO dbo.Tasks (Title) OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.CreatedAtUtc VALUES (@title)",
        connection);
    command.Parameters.Add("@title", System.Data.SqlDbType.NVarChar, MaxTitleLength).Value = request.Title;

    await using var reader = await command.ExecuteReaderAsync();
    await reader.ReadAsync();
    var task = ReadTask(reader);

    return Results.Created($"/tasks/{task.Id}", task);
});

app.MapPut("/tasks/{id:int}/complete", async (int id) =>
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    await using var command = new SqlCommand(
        "UPDATE dbo.Tasks SET IsCompleted = 1 OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.CreatedAtUtc WHERE Id = @id",
        connection);
    command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.NotFound();
    }

    return Results.Ok(ReadTask(reader));
});

app.MapPatch("/tasks/{id:int}", async (int id, UpdateTaskRequest request) =>
{
    if (request.Title is null && request.IsCompleted is null)
    {
        return Results.BadRequest("Send a title, isCompleted, or both.");
    }

    if (request.Title is not null && string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest("Title is required.");
    }

    if (request.Title is not null && request.Title.Length > MaxTitleLength)
    {
        return Results.BadRequest($"Title must be {MaxTitleLength} characters or fewer.");
    }

    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    await using var command = new SqlCommand(
        "UPDATE dbo.Tasks SET Title = COALESCE(@title, Title), IsCompleted = COALESCE(@isCompleted, IsCompleted) OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.CreatedAtUtc WHERE Id = @id",
        connection);
    command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;
    command.Parameters.Add("@title", System.Data.SqlDbType.NVarChar, MaxTitleLength).Value = (object?)request.Title ?? DBNull.Value;
    command.Parameters.Add("@isCompleted", System.Data.SqlDbType.Bit).Value = (object?)request.IsCompleted ?? DBNull.Value;

    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.NotFound();
    }

    return Results.Ok(ReadTask(reader));
});

app.MapDelete("/tasks/{id:int}", async (int id) =>
{
    await using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    await using var command = new SqlCommand("DELETE FROM dbo.Tasks WHERE Id = @id", connection);
    command.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = id;

    var rows = await command.ExecuteNonQueryAsync();
    if (rows == 0)
    {
        return Results.NotFound();
    }

    return Results.NoContent();
});

app.Run();

static TaskItem ReadTask(SqlDataReader reader) => new(
    reader.GetInt32(0),
    reader.GetString(1),
    reader.GetBoolean(2),
    reader.GetDateTime(3));

record TaskItem(int Id, string Title, bool IsCompleted, DateTime CreatedAtUtc);

record CreateTaskRequest(string? Title);

record UpdateTaskRequest(string? Title, bool? IsCompleted);
