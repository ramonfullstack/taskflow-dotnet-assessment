using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Tasks;
using TaskFlow.Domain.Tasks;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(TaskService tasks) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TaskResponse>>> List(
        [FromQuery] TaskState? status, [FromQuery, MaxLength(120)] string? search, CancellationToken cancellationToken)
    {
        var result = await tasks.ListAsync(CurrentUserId, status, search, cancellationToken);
        return Ok(result.Select(TaskResponse.From));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await tasks.GetByIdAsync(id, CurrentUserId, cancellationToken);
        return result is null ? NotFound() : Ok(TaskResponse.From(result));
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TaskResponse>> Create(TaskBody body, CancellationToken cancellationToken)
    {
        var result = await tasks.CreateAsync(CurrentUserId,
            new CreateTaskRequest(body.Title, body.Description, body.Status!.Value, body.DueDate), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, TaskResponse.From(result));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskResponse>> Update(Guid id, TaskBody body, CancellationToken cancellationToken)
    {
        var result = await tasks.UpdateAsync(id, CurrentUserId,
            new UpdateTaskRequest(body.Title, body.Description, body.Status!.Value, body.DueDate), cancellationToken);
        return result is null ? NotFound() : Ok(TaskResponse.From(result));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await tasks.DeleteAsync(id, CurrentUserId, cancellationToken) ? NoContent() : NotFound();

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}

public sealed record TaskBody(
    [Required, MinLength(3), MaxLength(120)] string Title,
    [MaxLength(1000)] string? Description,
    [Required] TaskState? Status,
    DateOnly? DueDate);

public sealed record TaskResponse(Guid Id, string Title, string? Description, TaskState Status, DateOnly? DueDate,
    string UserId, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static TaskResponse From(TaskItem item) => new(item.Id, item.Title, item.Description, item.Status,
        item.DueDate, item.UserId, item.CreatedAt, item.UpdatedAt);
}
