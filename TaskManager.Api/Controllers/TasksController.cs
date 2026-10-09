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
        [FromQuery] long projectId,
        [FromQuery] TaskManager.Api.Models.TaskStatus? status,
        [FromQuery] TaskPriority? priority,
        [FromQuery] long? assigneeId,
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

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ProjectTask>> Get(long id, CancellationToken ct)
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
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        try
        {
            var task = await service.CreateAsync(request, actorId, ct);
            return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
        }
        catch (KeyNotFoundException e) { return NotFound(new { message = e.Message }); }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<ProjectTask>> Update(
        long id,
        UpdateTaskRequest request,
        CancellationToken ct
    )
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        try
        {
            var task = await service.UpdateAsync(id, request, actorId, ct);
            return task is null ? NotFound() : Ok(task);
        }
        catch (InvalidOperationException e) { return BadRequest(new { message = e.Message }); }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        return await service.DeleteAsync(id, actorId, ct) ? NoContent() : NotFound();
    }

    [HttpGet("{id:long}/history")]
    public async Task<ActionResult<IEnumerable<TaskHistoryDto>>> History(
        long id,
        CancellationToken ct
    )
    {
        if (!await db.Tasks.AnyAsync(x => x.Id == id, ct))
            return NotFound();
        return Ok(
            await db
                .TaskHistory.AsNoTracking()
                .Where(x => x.TaskId == id)
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new TaskHistoryDto(
                    x.Id,
                    x.UserId,
                    x.CreatedAt,
                    x.Field,
                    x.OldValue,
                    x.NewValue
                ))
                .ToListAsync(ct)
        );
    }

    private bool TryGetActorId(out long actorId) =>
        long.TryParse(Request.Headers["X-User-Id"], out actorId) && actorId > 0;
}
