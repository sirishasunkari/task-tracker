using TaskTracker.Models;

namespace TaskTracker.Data;

/// <summary>
/// Data layer contract. Only this layer knows about SQL; services depend on this interface,
/// so the database can be swapped (or faked in unit tests) without touching business rules.
/// </summary>
public interface ITaskRepository
{
    /// <summary>Returns every task ordered by id.</summary>
    Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Inserts a task and returns the stored row, including the database-generated id and timestamp.</summary>
    Task<TaskItem> AddAsync(string title, CancellationToken cancellationToken);

    /// <summary>Marks a task complete. Returns <c>null</c> when the id does not exist.</summary>
    Task<TaskItem?> CompleteAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Updates only the fields that are not <c>null</c>. Returns <c>null</c> when the id does not exist.
    /// </summary>
    Task<TaskItem?> UpdateAsync(int id, string? title, bool? isCompleted, CancellationToken cancellationToken);

    /// <summary>Deletes a task. Returns <c>false</c> when the id does not exist.</summary>
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
