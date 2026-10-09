using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Models;

namespace TaskManager.Api.Data;

public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    // Твои таблицы (Workspaces и Projects)
    public DbSet<Workspace> Workspaces => Set<Workspace>();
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
            entity.HasIndex(x => new { x.ProjectId, x.Status });
            entity.HasIndex(x => new { x.ProjectId, x.Priority });
            entity.Property(x => x.Tags).HasColumnType("text[]");
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.Priority).HasConversion<string>();
            entity.HasOne(x => x.ParentTask).WithMany(x => x.Subtasks)
                .HasForeignKey(x => x.ParentTaskId).OnDelete(DeleteBehavior.Restrict);
        });

        // Конфигурация TaskHistory от коллеги
        modelBuilder.Entity<TaskHistory>(entity =>
        {
            entity.ToTable("task_history");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TaskId, x.ChangedAt });
            entity.HasOne(x => x.Task).WithMany(x => x.History)
                .HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        });

        // Конфигурация TaskComment от коллеги
        modelBuilder.Entity<TaskComment>(entity =>
        {
            entity.ToTable("task_comments");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.TaskId, x.CreatedAt });
            entity.HasOne(x => x.Task).WithMany(x => x.Comments)
                .HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
