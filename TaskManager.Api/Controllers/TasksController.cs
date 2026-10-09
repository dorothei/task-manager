using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.Dtos;
using TaskManager.Api.Models;
using TaskManager.Api.Services;

namespace TaskManager.Api.Controllers;

[ApiController, Route("api/tasks")]
public class TasksController(TaskManagerDbContext db, TaskService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> List(
        [FromQuery] Guid projectId,
        [FromQuery] TaskManager.Api.Models.TaskStatus? status,
        [FromQuery] TaskPriority? priority,
        [FromQuery] Guid? assigneeId,
        [FromQuery] string[]? tags,
        [FromQuery] DateTimeOffset? deadlineFrom,
        [FromQuery] DateTimeOffset? deadlineTo,
        [FromQuery] string? search,
        CancellationToken ct
    )
    {
        var query = db.Tasks.AsNoTracking().Where(x => x.ProjectId == projectId);
        if (status is not null)
            query = query.Where(x => x.Status == status);
        if (priority is not null)
            query = query.Where(x => x.Priority == priority);
        if (assigneeId is not null)
            query = query.Where(x => x.AssigneeId == assigneeId);
        if (tags is { Length: > 0 })
        {
            foreach (var tag in tags)
            {
                query = query.Where(x => x.Tags.Contains(tag));
            }
        }
        if (deadlineFrom is not null)
            query = query.Where(x => x.Deadline >= deadlineFrom);
        if (deadlineTo is not null)
            query = query.Where(x => x.Deadline <= deadlineTo);
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Title.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        }
        return Ok(await query.OrderBy(x => x.Deadline).ThenBy(x => x.Priority).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectTask>> Get(Guid id, CancellationToken ct)
    {
        var task = await db
            .Tasks.AsNoTracking()
            .Include(x => x.Subtasks)
                .ThenInclude(s => s.Subtasks)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        return task is null ? NotFound() : Ok(task);
    }

    [HttpPost]
    public async Task<ActionResult<ProjectTask>> Create(
        CreateTaskRequest request,
        CancellationToken ct
    )
    {
        try
        {
            var task = await service.CreateAsync(request, ActorId(), ct);
            return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
        }
        catch (KeyNotFoundException e) { return NotFound(new { message = e.Message }); }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<ProjectTask>> Update(
        Guid id,
        UpdateTaskRequest request,
        CancellationToken ct
    )
    {
        try
        {
            var task = await service.UpdateAsync(id, request, ActorId(), ct);
            return task is null ? NotFound() : Ok(task);
        }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await service.DeleteAsync(id, ActorId(), ct) ? NoContent() : NotFound();

    [HttpGet("{id:guid}/history")]
    public async Task<ActionResult<IEnumerable<TaskHistoryDto>>> History(
        Guid id,
        CancellationToken ct
    )
    {
        if (!await db.Tasks.AnyAsync(x => x.Id == id, ct))
            return NotFound();
        return Ok(
            await db
                .TaskHistory.AsNoTracking()
                .Where(x => x.TaskId == id)
                .OrderByDescending(x => x.ChangedAt)
                .Select(x => new TaskHistoryDto(
                    x.Id,
                    x.ChangedById,
                    x.ChangedAt,
                    x.FieldName,
                    x.OldValue,
                    x.NewValue
                ))
                .ToListAsync(ct)
        );
    }

    private Guid ActorId() =>
        Guid.TryParse(Request.Headers["X-User-Id"], out var id) ? id : Guid.Empty;
}
