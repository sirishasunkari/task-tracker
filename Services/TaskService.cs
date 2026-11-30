using TaskTracker.Data;
using TaskTracker.Models;

namespace TaskTracker.Services;

/// <summary>
/// Business layer: owns the rules (what a valid title is, what "not found" means).
/// It knows nothing about HTTP or SQL, so it can be unit-tested with a fake <see cref="ITaskRepository"/>.
/// </summary>
public sealed class TaskService(ITaskRepository repository)
{
    public Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken) =>
        repository.GetAllAsync(cancellationToken);

    public async Task<TaskResult> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var error = ValidateTitle(request.Title);
        if (error is not null)
        {
            return TaskResult.Invalid(error);
        }

        var task = await repository.AddAsync(request.Title!, cancellationToken);
        return TaskResult.Ok(task);
    }

    public async Task<TaskResult> CompleteAsync(int id, CancellationToken cancellationToken)
    {
        var task = await repository.CompleteAsync(id, cancellationToken);
        return task is null ? TaskResult.NotFound() : TaskResult.Ok(task);
    }

    public async Task<TaskResult> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        if (request.Title is null && request.IsCompleted is null)
        {
            return TaskResult.Invalid("Send a title, isCompleted, or both.");
        }

        // Validate the title only when the caller sent one; null means "leave the title unchanged".
        if (request.Title is not null)
        {
            var error = ValidateTitle(request.Title);
            if (error is not null)
            {
                return TaskResult.Invalid(error);
            }
        }

        var task = await repository.UpdateAsync(id, request.Title, request.IsCompleted, cancellationToken);
        return task is null ? TaskResult.NotFound() : TaskResult.Ok(task);
    }

    public async Task<TaskResult> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);
        return deleted ? TaskResult.Ok() : TaskResult.NotFound();
    }

    /// <summary>Returns an error message for an invalid title, or <c>null</c> when the title is valid.</summary>
    private static string? ValidateTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Title is required.";
        }

        if (title.Length > TaskLimits.MaxTitleLength)
        {
            return $"Title must be {TaskLimits.MaxTitleLength} characters or fewer.";
        }

        return null;
    }
}
