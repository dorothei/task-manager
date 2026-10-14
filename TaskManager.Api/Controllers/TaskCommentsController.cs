using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct))
            return NotFound();

        var query = db.TaskComments
            .AsNoTracking()
            .Where(x => x.TaskId == taskId);

        if (db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            var comments = await query.ToListAsync(ct);
            return Ok(comments.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id));
        }

        return Ok(await query
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<TaskComment>> Add(long taskId, CreateCommentRequest request, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized(new { message = "ID пользователя отсутствует или недействителен." });

        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Текст комментария не может быть пустым." });

        if (!await db.Tasks.AnyAsync(x => x.Id == taskId, ct))
            return NotFound();

        var content = request.Body.Trim();
        var comment = new TaskComment { TaskId = taskId, UserId = actorId, Content = content };

        db.TaskComments.Add(comment);
        await db.SaveChangesAsync(ct);

        return Ok(comment);
    }

    [HttpDelete("{commentId:long}")]
    public async Task<IActionResult> Delete(long taskId, long commentId, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized(new { message = "ID пользователя отсутствует или недействителен." });

        var comment = await db.TaskComments.SingleOrDefaultAsync(x => x.Id == commentId && x.TaskId == taskId, ct);
        if (comment is null)
            return NotFound();

        if (comment.UserId != actorId)
            return Forbid();

        db.TaskComments.Remove(comment);
        await db.SaveChangesAsync(ct);

        return NoContent();
    }

    private bool TryGetActorId(out long actorId) =>
        long.TryParse(User.FindFirstValue("sub"), out actorId) && actorId > 0;
}
