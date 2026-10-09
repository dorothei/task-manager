using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public sealed record WorkspaceResponse(
    long Id,
    string Name,
    string? Description,
    string? Avatar,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<WorkspaceMemberResponse> Members);

public sealed record WorkspaceMemberResponse(
    long UserId,
    WorkspaceRole Role,
    DateTimeOffset JoinedAt);