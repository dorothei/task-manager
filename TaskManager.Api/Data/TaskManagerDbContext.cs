using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Models;

namespace TaskManager.Api.Data;

public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    // Твои таблицы (Workspaces и Projects)
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Project> Projects => Set<Project>();

    // Таблицы коллеги (Tasks, History, Comments)
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<TaskHistory> TaskHistory => Set<TaskHistory>();
    public DbSet<TaskComment> TaskComments => Set<TaskComment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum<WorkspaceRole>("workspace_role");
        modelBuilder.HasPostgresEnum<ProjectStatus>("project_status");
        modelBuilder.HasPostgresEnum<TaskManager.Api.Models.TaskStatus>("task_status");
        modelBuilder.HasPostgresEnum<TaskPriority>("task_priority");

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(user => user.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(user => user.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        });

        // Конфигурация Workspaces
        modelBuilder.Entity<Workspace>(entity =>
        {
            entity.ToTable("workspaces");
            entity.HasKey(workspace => workspace.Id);
            entity.Property(workspace => workspace.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(workspace => workspace.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            entity.Property(workspace => workspace.Description).HasColumnName("description");
            entity.Property(workspace => workspace.Avatar).HasColumnName("avatar").HasMaxLength(20);
            entity.Property(workspace => workspace.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(workspace => workspace.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        });

        // Конфигурация WorkspaceMembers
        modelBuilder.Entity<WorkspaceMember>(entity =>
        {
            entity.ToTable("workspace_members");
            entity.HasKey(member => member.Id);
            entity.Property(member => member.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(member => member.WorkspaceId).HasColumnName("workspace_id");
            entity.Property(member => member.UserId).HasColumnName("user_id");
            entity.Property(member => member.Role).HasColumnName("role").HasDefaultValue(WorkspaceRole.Member);
            entity.Property(member => member.JoinedAt).HasColumnName("joined_at").HasDefaultValueSql("now()");
            entity.HasIndex(member => new { member.WorkspaceId, member.UserId }).IsUnique();
            entity.HasOne(member => member.Workspace)
                .WithMany(workspace => workspace.Members)
                .HasForeignKey(member => member.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Конфигурация Projects
        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("projects");
            entity.HasKey(project => project.Id);
            entity.Property(project => project.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(project => project.WorkspaceId).HasColumnName("workspace_id");
            entity.Property(project => project.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            entity.Property(project => project.Description).HasColumnName("description");
            entity.Property(project => project.Color).HasColumnName("color").HasMaxLength(20);
            entity.Property(project => project.StartDate).HasColumnName("start_date").HasColumnType("date");
            entity.Property(project => project.Deadline).HasColumnName("deadline").HasColumnType("date");
            entity.Property(project => project.Status).HasColumnName("status").HasDefaultValue(ProjectStatus.Active);
            entity.Property(project => project.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(project => project.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
            entity.HasOne(project => project.Workspace)
                .WithMany(workspace => workspace.Projects)
                .HasForeignKey(project => project.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(table => table.HasCheckConstraint(
                "chk_project_dates",
                "deadline IS NULL OR start_date IS NULL OR deadline >= start_date"));
        });

        // Конфигурация Tasks от коллеги
        modelBuilder.Entity<ProjectTask>(entity =>
        {
            entity.ToTable("tasks");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(x => x.ProjectId).HasColumnName("project_id");
            entity.Property(x => x.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
            entity.Property(x => x.Description).HasColumnName("description");
            entity.Property(x => x.Status).HasColumnName("status")
                .HasDefaultValue(TaskManager.Api.Models.TaskStatus.Backlog);
            entity.Property(x => x.Priority).HasColumnName("priority").HasDefaultValue(TaskPriority.Medium);
            entity.Property(x => x.AssigneeId).HasColumnName("assignee_id");
            entity.Property(x => x.CreatedById).HasColumnName("reporter_id");
            entity.Property(x => x.Deadline).HasColumnName("due_date");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
            entity.Property(x => x.ParentTaskId).HasColumnName("parent_task_id");
            entity.HasIndex(x => new { x.ProjectId, x.Status });
            entity.HasIndex(x => new { x.ProjectId, x.Priority });
            entity.Property(x => x.Tags).HasColumnName("tags").HasColumnType("text[]");
            entity.Property(x => x.Progress).HasColumnName("progress").HasDefaultValue(0);
            entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.AssigneeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.ParentTask).WithMany(x => x.Subtasks)
                .HasForeignKey(x => x.ParentTaskId).OnDelete(DeleteBehavior.Cascade);
        });

        // Конфигурация TaskHistory от коллеги
        modelBuilder.Entity<TaskHistory>(entity =>
        {
            entity.ToTable("task_history");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(x => x.TaskId).HasColumnName("task_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Field).HasColumnName("field").HasMaxLength(100).IsRequired();
            entity.Property(x => x.OldValue).HasColumnName("old_value");
            entity.Property(x => x.NewValue).HasColumnName("new_value");
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.HasIndex(x => new { x.TaskId, x.CreatedAt });
            entity.HasOne(x => x.Task).WithMany(x => x.History)
                .HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Конфигурация TaskComment от коллеги
        modelBuilder.Entity<TaskComment>(entity =>
        {
            entity.ToTable("comments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            entity.Property(x => x.TaskId).HasColumnName("task_id");
            entity.Property(x => x.UserId).HasColumnName("user_id");
            entity.Property(x => x.Content).HasColumnName("content").IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
            entity.HasIndex(x => new { x.TaskId, x.CreatedAt });
            entity.HasOne(x => x.Task).WithMany(x => x.Comments)
                .HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
