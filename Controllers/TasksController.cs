using Microsoft.AspNetCore.Mvc;
using TaskTracker.Models;
using TaskTracker.Services;

namespace TaskTracker.Controllers;

/// <summary>
/// API layer for <c>/tasks</c>. Kept thin: it binds the request, calls <see cref="TaskService"/>,
/// and turns the result into an HTTP status code. No SQL and no business rules here.
/// </summary>
/// <remarks>
/// <c>[ApiController]</c> reads complex parameters from the JSON body and returns 400 automatically
/// for malformed JSON. <c>[Route("tasks")]</c> is the base path for every action below.
/// </remarks>
[ApiController]
[Route("tasks")]
public sealed class TasksController(TaskService taskService) : ControllerBase
{
    /// <summary><c>GET /tasks</c>: 200 with every task.</summary>
    [HttpGet]
    public Task<IReadOnlyList<TaskItem>> GetAll(CancellationToken cancellationToken) =>
        taskService.GetAllAsync(cancellationToken);

    /// <summary><c>POST /tasks</c>: 201 with a Location header, or 400 for an invalid title.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await taskService.CreateAsync(request, cancellationToken);
        return ToActionResult(result, task => Created($"/tasks/{task!.Id}", task));
    }

    /// <summary><c>PUT /tasks/{id}/complete</c>: 200 with the task, or 404.</summary>
    [HttpPut("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var result = await taskService.CompleteAsync(id, cancellationToken);
        return ToActionResult(result, task => Ok(task));
    }

    /// <summary><c>PATCH /tasks/{id}</c>: 200 with the task, 400 for an empty body or invalid title, or 404.</summary>
    [HttpPatch("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await taskService.UpdateAsync(id, request, cancellationToken);
        return ToActionResult(result, task => Ok(task));
    }

    /// <summary><c>DELETE /tasks/{id}</c>: 204, or 404.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await taskService.DeleteAsync(id, cancellationToken);
        return ToActionResult(result, _ => NoContent());
    }

    /// <summary>
    /// One place that maps service outcomes to HTTP: Invalid → 400, NotFound → 404, Success → the action's own response.
    /// </summary>
    private IActionResult ToActionResult(TaskResult result, Func<TaskItem?, IActionResult> onSuccess) => result.Outcome switch
    {
        TaskOutcome.Invalid => BadRequest(result.Error),
        TaskOutcome.NotFound => NotFound(),
        _ => onSuccess(result.Task),
    };
}
