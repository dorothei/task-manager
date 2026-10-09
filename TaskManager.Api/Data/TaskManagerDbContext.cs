using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Models;

namespace TaskManager.Api.Data;

public sealed class TaskManagerDbContext(DbContextOptions<TaskManagerDbContext> options) : DbContext(options)
{
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum<WorkspaceRole>("workspace_role");
        modelBuilder.HasPostgresEnum<ProjectStatus>("project_status");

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
    }
}