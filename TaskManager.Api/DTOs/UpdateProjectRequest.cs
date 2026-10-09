using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.DTOs;

public sealed class UpdateProjectRequest
{
    [Required]
    [StringLength(150)]
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    [StringLength(20)]
    public string? Color { get; init; }

    public DateOnly? StartDate { get; init; }
    public DateOnly? Deadline { get; init; }

    [Required]
    [EnumDataType(typeof(ProjectStatus))]
    public ProjectStatus? Status { get; init; }
}