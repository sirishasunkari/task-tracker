namespace TaskTracker.Models;

/// <summary>
/// A task as stored in <c>dbo.Tasks</c> and returned to clients as JSON.
/// </summary>
public sealed record TaskItem(int Id, string Title, bool IsCompleted, DateTime CreatedAtUtc);

/// <summary>
/// Shared limits. <see cref="MaxTitleLength"/> must match <c>Title NVARCHAR(200)</c> in <c>sql\01-create-tasks.sql</c>.
/// </summary>
public static class TaskLimits
{
    public const int MaxTitleLength = 200;
}
