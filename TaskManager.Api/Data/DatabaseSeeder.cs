using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Models;

namespace TaskManager.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskManagerDbContext>();
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
        {
            var localMembership = await db.WorkspaceMembers
                .Where(member => member.UserId == 1)
                .OrderBy(member => member.Id)
                .FirstOrDefaultAsync();

            if (localMembership is not null && localMembership.Role != WorkspaceRole.Owner)
            {
                localMembership.Role = WorkspaceRole.Owner;
                await db.SaveChangesAsync();
            }

            return;
        }

        var user = new User
        {
            Id = 1,
            Name = "Локальный пользователь",
            Email = "local@example.com",
            PasswordHash = string.Empty,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        user.PasswordHash = new Microsoft.AspNetCore.Identity.PasswordHasher<User>()
            .HashPassword(user, "local-development-password");
        var workspace = new Workspace
        {
            Name = "Моё рабочее пространство",
            Description = "Локальное рабочее пространство для разработки",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        workspace.Members.Add(new WorkspaceMember { UserId = user.Id, Role = WorkspaceRole.Owner, JoinedAt = DateTimeOffset.UtcNow });

        db.Users.Add(user);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync();

        var project = new Project
        {
            WorkspaceId = workspace.Id,
            Name = "Общие задачи",
            Description = "Проект для локальной разработки",
            Status = ProjectStatus.Active,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        db.Tasks.Add(new ProjectTask
        {
            ProjectId = project.Id,
            Title = "Проверить интеграцию",
            Description = "Тестовая задача из локальной SQLite базы",
            Status = TaskManager.Api.Models.TaskStatus.Todo,
            Priority = TaskPriority.Medium,
            CreatedById = user.Id,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
