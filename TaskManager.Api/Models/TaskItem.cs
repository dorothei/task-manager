namespace TaskManager.Api.Models;

public class TaskItem
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public long CreatedById { get; set; }
    public long? AssignedToId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}