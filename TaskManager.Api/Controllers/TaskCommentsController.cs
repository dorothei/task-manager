using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.Dtos;
using TaskManager.Api.Models;

namespace TaskManager.Api.Controllers;

[ApiController, Route("api/tasks/{taskId:guid}/comments")]
public class TaskCommentsController(TaskManagerDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaskComment>>> List(Guid taskId, CancellationToken ct)
    {
        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct)) return NotFound();
        return Ok(await db.TaskComments.AsNoTracking().Where(x => x.TaskId == taskId).OrderBy(x => x.CreatedAt).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<TaskComment>> Add(Guid taskId, CreateCommentRequest request, CancellationToken ct)
    {
        var actorId = ActorId();
        if (actorId == Guid.Empty) return Unauthorized(new { message = "ID пользователя отсутствует или недействителен."});
        if (string.IsNullOrWhiteSpace(request.Body)) return BadRequest(new { message = "Текст комментария не может быть пустым."});
        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct)) return NotFound();
        var comment = new TaskComment { TaskId = taskId, AuthorId = actorId, Body = request.Body.Trim() };
        db.TaskComments.Add(comment); await db.SaveChangesAsync(ct); return Ok(comment);
    }

    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid taskId, Guid commentId, CancellationToken ct)
    {
        var actorId = ActorId();
        if (actorId == Guid.Empty) return Unauthorized(new { message = "ID пользователя отсутствует или недействителен"});
        var comment = await db.TaskComments.SingleOrDefaultAsync(x => x.Id == commentId && x.TaskId == taskId, ct);
        if (comment is null) return NotFound();
        if (comment.AuthorId != actorId) return Forbid();
        db.TaskComments.Remove(comment); await db.SaveChangesAsync(ct); return NoContent();
    }

    private Guid ActorId() => Guid.TryParse(Request.Headers["X-User-Id"], out var id) ? id : Guid.Empty;
}
