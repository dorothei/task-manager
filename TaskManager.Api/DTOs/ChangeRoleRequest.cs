using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public sealed class ChangeRoleRequest
{
    [Required]
    [EnumDataType(typeof(WorkspaceRole))]
    public WorkspaceRole? Role { get; init; }
}