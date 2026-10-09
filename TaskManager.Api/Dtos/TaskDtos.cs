using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.Dtos;

public sealed class CreateTaskRequest
{
    [Required, MaxLength(300)] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Required] public Guid ProjectId { get; set; }
    public Guid? ParentTaskId { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public Guid? AssigneeId { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
}

public sealed class UpdateTaskRequest
{
    [MaxLength(300)] public string? Title { get; set; }
    public string? Description { get; set; }
    public TaskManager.Api.Models.TaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public Guid? AssigneeId { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    [Range(0, 100)] public decimal? Progress { get; set; }
    public string[]? Tags { get; set; }
}

public sealed class CreateCommentRequest
{
    [Required, MaxLength(5000)] public string Body { get; set; } = string.Empty;
}

public sealed record TaskHistoryDto(Guid Id, Guid ChangedById, DateTimeOffset ChangedAt, string FieldName, string? OldValue, string? NewValue);
