using System.Text.Json.Serialization;

namespace TaskManager.Api.Models;

public class TaskHistory
{
    public long Id { get; set; }
    public long TaskId { get; set; }
    public long UserId { get; set; }
    public string Field { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    [JsonIgnore] public ProjectTask Task { get; set; } = null!;
}
