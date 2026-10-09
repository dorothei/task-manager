namespace TaskManager.Api.Models;
public class User { public long Id { get; set; }
public string Name { get; set; } = string.Empty;

public string Email { get; set; } = string.Empty;

public string PasswordHash { get; set; } = string.Empty;

public DateTime CreatedAt { get; set; }

public DateTime UpdatedAt { get; set; }
}