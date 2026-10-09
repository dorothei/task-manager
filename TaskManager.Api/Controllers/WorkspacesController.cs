using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/workspaces")]
public sealed class WorkspacesController : ControllerBase
{
    private readonly TaskManagerDbContext dbContext;

    public WorkspacesController(TaskManagerDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WorkspaceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<WorkspaceResponse>>> GetWorkspaces(CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var workspaces = await dbContext.Workspaces
            .AsNoTracking()
            .Where(workspace => workspace.Members.Any(member => member.UserId == userId))
            .OrderBy(workspace => workspace.Id)
            .Select(workspace => new WorkspaceResponse(
                workspace.Id,
                workspace.Name,
                workspace.Description,
                workspace.Avatar,
                workspace.CreatedAt,
                workspace.UpdatedAt,
                workspace.Members
                    .OrderBy(member => member.Id)
                    .Select(member => new WorkspaceMemberResponse(member.UserId, member.Role, member.JoinedAt))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return Ok(workspaces);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType<WorkspaceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkspaceResponse>> GetWorkspace(long id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var workspace = await dbContext.Workspaces
            .AsNoTracking()
            .Where(item => item.Id == id)
            .Select(item => new WorkspaceResponse(
                item.Id,
                item.Name,
                item.Description,
                item.Avatar,
                item.CreatedAt,
                item.UpdatedAt,
                item.Members
                    .OrderBy(member => member.Id)
                    .Select(member => new WorkspaceMemberResponse(member.UserId, member.Role, member.JoinedAt))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        if (workspace is null)
        {
            return NotFound();
        }

        if (!await IsMemberAsync(id, userId, cancellationToken))
        {
            return Forbid();
        }

        return Ok(workspace);
    }

    [HttpPost]
    [ProducesResponseType<WorkspaceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<WorkspaceResponse>> CreateWorkspace(
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var workspace = new Workspace
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            Avatar = request.Avatar
        };
        workspace.Members.Add(new WorkspaceMember
        {
            UserId = userId,
            Role = WorkspaceRole.Owner
        });

        dbContext.Workspaces.Add(workspace);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = ToResponse(workspace);
        return CreatedAtAction(nameof(GetWorkspace), new { id = workspace.Id }, response);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<WorkspaceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkspaceResponse>> UpdateWorkspace(
        long id,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var workspace = await dbContext.Workspaces
            .Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (workspace is null)
        {
            return NotFound();
        }

        if (!await CanManageAsync(id, userId, cancellationToken))
        {
            return Forbid();
        }

        workspace.Name = request.Name.Trim();
        workspace.Description = request.Description;
        workspace.Avatar = request.Avatar;
        workspace.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(workspace));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteWorkspace(long id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var workspace = await dbContext.Workspaces
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (workspace is null)
        {
            return NotFound();
        }

        if (!await CanManageAsync(id, userId, cancellationToken))
        {
            return Forbid();
        }

        dbContext.Workspaces.Remove(workspace);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetCurrentUserId(out long userId)
    {
        // ВРЕМЕННЫЙ ХАРДКОД ДЛЯ ТЕСТОВ (Пользователь Артём из init.sql с ID = 1)
        userId = 1;
        return true;

        // убрать после настройки аутентификации
        // var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        // return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out userId);
    }

    private Task<bool> IsMemberAsync(long workspaceId, long userId, CancellationToken cancellationToken) =>
        dbContext.WorkspaceMembers.AnyAsync(
            member => member.WorkspaceId == workspaceId && member.UserId == userId,
            cancellationToken);

    private Task<bool> CanManageAsync(long workspaceId, long userId, CancellationToken cancellationToken) =>
        dbContext.WorkspaceMembers.AnyAsync(
            member => member.WorkspaceId == workspaceId
                && member.UserId == userId
                && (member.Role == WorkspaceRole.Owner || member.Role == WorkspaceRole.Admin),
            cancellationToken);

    private static WorkspaceResponse ToResponse(Workspace workspace) => new(
        workspace.Id,
        workspace.Name,
        workspace.Description,
        workspace.Avatar,
        workspace.CreatedAt,
        workspace.UpdatedAt,
        workspace.Members
            .OrderBy(member => member.Id)
            .Select(member => new WorkspaceMemberResponse(member.UserId, member.Role, member.JoinedAt))
            .ToList());
}