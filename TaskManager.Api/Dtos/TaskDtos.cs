using System.ComponentModel.DataAnnotations;
using TaskManager.Api.Models;

namespace TaskManager.Api.Dtos;

public sealed class CreateTaskRequest
{
    [Required, MaxLength(300)] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Range(1, long.MaxValue)] public long ProjectId { get; set; }
    public long? ParentTaskId { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public long? AssigneeId { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
}

public sealed class UpdateTaskRequest
{
    [MaxLength(300)] public string? Title { get; set; }
    public string? Description { get; set; }
    public TaskManager.Api.Models.TaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public long? AssigneeId { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    [Range(0, 100)] public decimal? Progress { get; set; }
    public string[]? Tags { get; set; }
}

public sealed class CreateCommentRequest
{
    [Required, MaxLength(5000)] public string Body { get; set; } = string.Empty;
}

public sealed record TaskHistoryDto(
    long Id,
    long UserId,
    DateTimeOffset CreatedAt,
    string Field,
    string? OldValue,
    string? NewValue);
