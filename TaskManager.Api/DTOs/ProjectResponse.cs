using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public sealed record ProjectResponse(
    long Id,
    long WorkspaceId,
    string Name,
    string? Description,
    string? Color,
    DateOnly? StartDate,
    DateOnly? Deadline,
    ProjectStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);