using System.ComponentModel.DataAnnotations;

namespace TaskManager.Api.DTOs;

public sealed class UpdateWorkspaceRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    [StringLength(20)]
    public string? Avatar { get; init; }
}