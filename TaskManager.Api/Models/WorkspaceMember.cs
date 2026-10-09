namespace TaskManager.Api.Models;

public class WorkspaceMember
{
    public long WorkspaceId { get; set; }
    public long UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
}