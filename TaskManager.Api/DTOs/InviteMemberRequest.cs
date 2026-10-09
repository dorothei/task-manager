using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public sealed class InviteMemberRequest
{
    [Range(1, long.MaxValue)]
    public long UserId { get; init; }

    [Required]
    [EnumDataType(typeof(WorkspaceRole))]
    public WorkspaceRole? Role { get; init; }
}