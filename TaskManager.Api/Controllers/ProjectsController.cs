using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TaskManager.Api.Data;
using TaskManager.Api.DTOs;
using TaskManager.Api.Models;

namespace TaskManager.Api.Controllers;

[ApiController, Authorize]
public sealed class ProjectsController(TaskManagerDbContext dbContext) : ControllerBase
{
    [HttpGet("api/workspaces/{wsId:long}/projects")]
    [ProducesResponseType<IReadOnlyList<ProjectResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ProjectResponse>>> GetWorkspaceProjects(
        long wsId,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        if (!await dbContext.Workspaces.AnyAsync(workspace => workspace.Id == wsId, cancellationToken))
        {
            return NotFound();
        }

        if (!await IsWorkspaceMemberAsync(wsId, userId, cancellationToken))
        {
            return Forbid();
        }

        var projects = await dbContext.Projects
            .AsNoTracking()
            .Where(project => project.WorkspaceId == wsId)
            .OrderBy(project => project.Id)
            .Select(project => new ProjectResponse(
                project.Id,
                project.WorkspaceId,
                project.Name,
                project.Description,
                project.Color,
                project.StartDate,
                project.Deadline,
                project.Status,
                project.CreatedAt,
                project.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Ok(projects);
    }

    [HttpPost("api/workspaces/{wsId:long}/projects")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> CreateProject(
        long wsId,
        CreateProjectRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        if (HasInvalidDateRange(request.StartDate, request.Deadline))
        {
            return BadRequest("Deadline must be on or after start date.");
        }

        if (!await dbContext.Workspaces.AnyAsync(workspace => workspace.Id == wsId, cancellationToken))
        {
            return NotFound();
        }

        var role = await GetWorkspaceRoleAsync(wsId, userId, cancellationToken);
        if (role is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return Forbid();
        }

        var project = new Project
        {
            WorkspaceId = wsId,
            Name = request.Name.Trim(),
            Description = request.Description,
            Color = request.Color,
            StartDate = request.StartDate,
            Deadline = request.Deadline,
            Status = request.Status ?? ProjectStatus.Active
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, ToResponse(project));
    }

    [HttpGet("api/projects/{id:long}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> GetProject(long id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var access = await dbContext.Projects
            .AsNoTracking()
            .Where(project => project.Id == id)
            .Select(project => new
            {
                Project = project,
                MemberRole = project.Workspace.Members
                    .Where(member => member.UserId == userId)
                    .Select(member => (WorkspaceRole?)member.Role)
                    .SingleOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (access is null)
        {
            return NotFound();
        }

        if (access.MemberRole is null)
        {
            return Forbid();
        }

        return Ok(ToResponse(access.Project));
    }

    [HttpPut("api/projects/{id:long}")]
    [ProducesResponseType<ProjectResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectResponse>> UpdateProject(
        long id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        if (HasInvalidDateRange(request.StartDate, request.Deadline))
        {
            return BadRequest("Deadline must be on or after start date.");
        }

        if (request.Status is not { } status)
        {
            return BadRequest();
        }

        var access = await dbContext.Projects
            .Where(project => project.Id == id)
            .Select(project => new
            {
                Project = project,
                MemberRole = project.Workspace.Members
                    .Where(member => member.UserId == userId)
                    .Select(member => (WorkspaceRole?)member.Role)
                    .SingleOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (access is null)
        {
            return NotFound();
        }

        if (access.MemberRole is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return Forbid();
        }

        access.Project.Name = request.Name.Trim();
        access.Project.Description = request.Description;
        access.Project.Color = request.Color;
        access.Project.StartDate = request.StartDate;
        access.Project.Deadline = request.Deadline;
        access.Project.Status = status;
        access.Project.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(access.Project));
    }

    [HttpDelete("api/projects/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(long id, CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Unauthorized();
        }

        var access = await dbContext.Projects
            .Where(project => project.Id == id)
            .Select(project => new
            {
                Project = project,
                MemberRole = project.Workspace.Members
                    .Where(member => member.UserId == userId)
                    .Select(member => (WorkspaceRole?)member.Role)
                    .SingleOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (access is null)
        {
            return NotFound();
        }

        if (access.MemberRole is not (WorkspaceRole.Owner or WorkspaceRole.Admin))
        {
            return Forbid();
        }

        if (access.Project.Status != ProjectStatus.Archived)
        {
            access.Project.Status = ProjectStatus.Archived;
            access.Project.UpdatedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return NoContent();
    }

    private bool TryGetCurrentUserId(out long userId)
    {
        // Temporary identity until authentication is configured, matching WorkspacesController.
        return long.TryParse(User.FindFirstValue("sub"), out userId) && userId > 0;
    }

    private Task<bool> IsWorkspaceMemberAsync(long workspaceId, long userId, CancellationToken cancellationToken) =>
        dbContext.WorkspaceMembers.AnyAsync(
            member => member.WorkspaceId == workspaceId && member.UserId == userId,
            cancellationToken);

    private Task<WorkspaceRole?> GetWorkspaceRoleAsync(
        long workspaceId,
        long userId,
        CancellationToken cancellationToken) =>
        dbContext.WorkspaceMembers
            .Where(member => member.WorkspaceId == workspaceId && member.UserId == userId)
            .Select(member => (WorkspaceRole?)member.Role)
            .SingleOrDefaultAsync(cancellationToken);

    private static bool HasInvalidDateRange(DateOnly? startDate, DateOnly? deadline) =>
        startDate.HasValue && deadline.HasValue && deadline.Value < startDate.Value;

    private static ProjectResponse ToResponse(Project project) => new(
        project.Id,
        project.WorkspaceId,
        project.Name,
        project.Description,
        project.Color,
        project.StartDate,
        project.Deadline,
        project.Status,
        project.CreatedAt,
        project.UpdatedAt);
}
