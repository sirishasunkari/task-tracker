using TaskTracker.Models;

namespace TaskTracker.Services;

/// <summary>The kinds of outcome a service call can have. The controller maps each one to an HTTP status code.</summary>
public enum TaskOutcome
{
    Success,
    Invalid,
    NotFound,
}

/// <summary>
/// Result of a service call. Returning an outcome (instead of throwing, or returning HTTP types)
/// keeps the service independent of HTTP.
/// </summary>
public sealed record TaskResult(TaskOutcome Outcome, TaskItem? Task = null, string? Error = null)
{
    public static TaskResult Ok(TaskItem? task = null) => new(TaskOutcome.Success, task);

    public static TaskResult Invalid(string error) => new(TaskOutcome.Invalid, Error: error);

    public static TaskResult NotFound() => new(TaskOutcome.NotFound);
}
