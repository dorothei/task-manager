namespace TaskManager.Api.Models;

public class Workspace
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long OwnerId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}