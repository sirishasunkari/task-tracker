namespace TaskTracker.Models;

/// <summary>
/// Body of <c>POST /tasks</c>. <c>Title</c> is nullable so a missing title reaches our own validation
/// and gets our own 400 message.
/// </summary>
public sealed record CreateTaskRequest(string? Title);

/// <summary>
/// Body of <c>PATCH /tasks/{id}</c>. Each field is nullable: <c>null</c> means "not sent, keep the current value".
/// </summary>
public sealed record UpdateTaskRequest(string? Title, bool? IsCompleted);
