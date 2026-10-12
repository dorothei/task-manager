using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManager.Api.Data;
using TaskManager.Api.Dtos;
using TaskManager.Api.Models;

namespace TaskManager.Api.Controllers;

[ApiController, Authorize, Route("api/tasks/{taskId:long}/comments")]
public class TaskCommentsController(TaskManagerDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskComment>>> List(long taskId, CancellationToken ct)
    {
        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct)) return NotFound();
        var comments = await db.TaskComments.AsNoTracking()
            .Where(x => x.TaskId == taskId)
            .ToListAsync(ct);
        return Ok(comments.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id));
    }

    [HttpPost]
    public async Task<ActionResult<TaskComment>> Add(long taskId, CreateCommentRequest request, CancellationToken ct)
    {
        var actorId = ActorId();
        if (actorId == 0) return Unauthorized(new { message = "ID пользователя отсутствует или недействителен."});
        if (string.IsNullOrWhiteSpace(request.Body)) return BadRequest(new { message = "Текст комментария не может быть пустым."});
        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct)) return NotFound();
        var comment = new TaskComment { TaskId = taskId, UserId = actorId, Content = request.Body.Trim() };
        db.TaskComments.Add(comment); await db.SaveChangesAsync(ct); return Ok(comment);
    }

    [HttpDelete("{commentId:long}")]
    public async Task<IActionResult> Delete(long taskId, long commentId, CancellationToken ct)
    {
        var actorId = ActorId();
        if (actorId == 0) return Unauthorized(new { message = "ID пользователя отсутствует или недействителен"});
        var comment = await db.TaskComments.SingleOrDefaultAsync(x => x.Id == commentId && x.TaskId == taskId, ct);
        if (comment is null) return NotFound();
        if (comment.UserId != actorId) return Forbid();
        db.TaskComments.Remove(comment); await db.SaveChangesAsync(ct); return NoContent();
    }

    private long ActorId() => long.TryParse(User.FindFirstValue("sub"), out var id) && id > 0 ? id : 0;
}
