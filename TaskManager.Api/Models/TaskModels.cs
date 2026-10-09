using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TaskManager.Api.Models;

public enum TaskStatus
{
    Backlog,
    Todo,
    InProgress,
    Review,
    Done,
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public class ProjectTask
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long? ParentTaskId { get; set; }
    [JsonIgnore] public ProjectTask? ParentTask { get; set; }
    public ICollection<ProjectTask> Subtasks { get; set; } = new List<ProjectTask>();
    [Required, MaxLength(300)] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskStatus Status { get; set; } = TaskStatus.Backlog;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public long? AssigneeId { get; set; }
    public DateTimeOffset? Deadline { get; set; }
    [Range(0, 100)] public double Progress { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
    public long CreatedById { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<TaskHistory> History { get; set; } = new List<TaskHistory>();
    public ICollection<TaskComment> Comments { get; set; } = new List<TaskComment>();
}

public class TaskComment
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    [JsonIgnore] public ProjectTask Task { get; set; } = null!;
    public long UserId { get; set; }
    [Required, MaxLength(5000)] public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
