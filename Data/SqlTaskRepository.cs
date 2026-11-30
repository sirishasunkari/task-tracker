using System.Data;
using Microsoft.Data.SqlClient;
using TaskTracker.Models;

namespace TaskTracker.Data;

/// <summary>
/// SQL Server implementation of <see cref="ITaskRepository"/> using plain ADO.NET.
/// Every value goes in as a SQL parameter (never string concatenation), which prevents SQL injection.
/// </summary>
public sealed class SqlTaskRepository(string connectionString) : ITaskRepository
{
    // Shared column lists so every query returns the same shape for ReadTask.
    private const string TaskColumns = "Id, Title, IsCompleted, CreatedAtUtc";
    private const string InsertedColumns = "INSERTED.Id, INSERTED.Title, INSERTED.IsCompleted, INSERTED.CreatedAtUtc";

    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new SqlCommand($"SELECT {TaskColumns} FROM dbo.Tasks ORDER BY Id", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var tasks = new List<TaskItem>();
        while (await reader.ReadAsync(cancellationToken))
        {
            tasks.Add(ReadTask(reader));
        }

        return tasks;
    }

    public async Task<TaskItem> AddAsync(string title, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);

        // OUTPUT INSERTED returns the new row in the same round trip, so no second SELECT is needed.
        await using var command = new SqlCommand(
            $"INSERT INTO dbo.Tasks (Title) OUTPUT {InsertedColumns} VALUES (@title)", connection);
        command.Parameters.Add("@title", SqlDbType.NVarChar, TaskLimits.MaxTitleLength).Value = title;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return ReadTask(reader);
    }

    public async Task<TaskItem?> CompleteAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new SqlCommand(
            $"UPDATE dbo.Tasks SET IsCompleted = 1 OUTPUT {InsertedColumns} WHERE Id = @id", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;

        return await ReadSingleOrNullAsync(command, cancellationToken);
    }

    public async Task<TaskItem?> UpdateAsync(int id, string? title, bool? isCompleted, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);

        // COALESCE(@value, Column) keeps the current column value when the parameter is NULL ("not sent").
        await using var command = new SqlCommand(
            "UPDATE dbo.Tasks SET Title = COALESCE(@title, Title), IsCompleted = COALESCE(@isCompleted, IsCompleted) " +
            $"OUTPUT {InsertedColumns} WHERE Id = @id",
            connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@title", SqlDbType.NVarChar, TaskLimits.MaxTitleLength).Value = (object?)title ?? DBNull.Value;
        command.Parameters.Add("@isCompleted", SqlDbType.Bit).Value = (object?)isCompleted ?? DBNull.Value;

        return await ReadSingleOrNullAsync(command, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = await OpenAsync(cancellationToken);
        await using var command = new SqlCommand("DELETE FROM dbo.Tasks WHERE Id = @id", connection);
        command.Parameters.Add("@id", SqlDbType.Int).Value = id;

        // ExecuteNonQuery returns the number of rows affected: 0 means the id did not exist.
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    /// <summary>
    /// Opens a new connection. SqlClient pools connections, so opening one per call is cheap
    /// and keeps the app stateless between requests.
    /// </summary>
    private async Task<SqlConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }

    /// <summary>Runs a command that returns at most one task row; returns <c>null</c> when no row matched.</summary>
    private static async Task<TaskItem?> ReadSingleOrNullAsync(SqlCommand command, CancellationToken cancellationToken)
    {
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadTask(reader) : null;
    }

    /// <summary>Maps the current reader row (in <see cref="TaskColumns"/> order) to a <see cref="TaskItem"/>.</summary>
    private static TaskItem ReadTask(SqlDataReader reader) => new(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetBoolean(2),
        reader.GetDateTime(3));
}
