using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskManager.Api.Data;
using TaskManager.Api.Dtos;
using TaskManager.Api.Models;

namespace TaskManager.Api.Services;

public class TaskService(TaskManagerDbContext db)
{
    public async Task<ProjectTask> CreateAsync(CreateTaskRequest request, long actorId, CancellationToken ct)
    {
        if (request.ParentTaskId is not null)
        {
            var parent = await db.Tasks.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.ParentTaskId, ct)
                ?? throw new KeyNotFoundException("Родительская задача не найдена");
            if (parent.ProjectId != request.ProjectId)
                throw new InvalidOperationException("Родительская задача должна принадлежать тому же проекту.");
            var depth = await GetDepthAsync(parent.Id, ct);
            if (depth >= 2)
                throw new InvalidOperationException("Превышена максимальная глубина вложенности задач (максимум 2 уровня).");
        }

        var task = new ProjectTask
        {
            ProjectId = request.ProjectId,
            ParentTaskId = request.ParentTaskId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            AssigneeId = request.AssigneeId,
            Deadline = request.Deadline,
            Tags = NormalizeTags(request.Tags),
            CreatedById = actorId,
            History = new List<TaskHistory>()
        };
        db.Tasks.Add(task);
        AddHistory(task, actorId, "created", null, "true");
        await db.SaveChangesAsync(ct);
        await RecalculateParentsAsync(task.ParentTaskId, actorId, ct);
        return task;
    }

    public async Task<ProjectTask?> UpdateAsync(long id, UpdateTaskRequest request, long actorId, CancellationToken ct)
    {
        var task = await db.Tasks
            .Include(x => x.Subtasks)
            .Include(x => x.History)
            .SingleOrDefaultAsync(x => x.Id == id, ct);
        if (task is null)
            return null;
            
        var changes = new List<(string Field, string? OldVal, string? NewVal)>();
        void Change<T>(string name, T oldValue, T newValue, Action apply)
        {
            if (!EqualityComparer<T>.Default.Equals(oldValue, newValue))
            {
                changes.Add((name, Serialize(oldValue), Serialize(newValue)));
                apply();
            }
        }
        
        if (request.Title is not null) Change("title", task.Title, request.Title.Trim(), () => task.Title = request.Title.Trim());
        if (request.Description is not null) Change("description", task.Description, request.Description, () => task.Description = request.Description);
        if (request.Status is not null) Change("status", task.Status, request.Status.Value, () => task.Status = request.Status.Value);
        if (request.Priority is not null) Change("priority", task.Priority, request.Priority.Value, () => task.Priority = request.Priority.Value);
        if (request.AssigneeId is not null) Change<long?>("assigneeId", task.AssigneeId, request.AssigneeId, () => task.AssigneeId = request.AssigneeId);
        if (request.Deadline is not null) Change<DateTimeOffset?>("deadline", task.Deadline, request.Deadline, () => task.Deadline = request.Deadline);
        if (request.Progress is not null && (task.Subtasks == null || task.Subtasks.Count == 0)) 
            Change("progress", task.Progress, (double)request.Progress.Value, () => task.Progress = (double)request.Progress.Value);
        if (request.Tags is not null) Change("tags", task.Tags, NormalizeTags(request.Tags), () => task.Tags = NormalizeTags(request.Tags));
        
        if (changes.Count > 0)
        {
            task.UpdatedAt = DateTimeOffset.UtcNow;
            foreach (var c in changes)
                AddHistory(task, actorId, c.Field, c.OldVal, c.NewVal);
            await db.SaveChangesAsync(ct);
            await RecalculateParentsAsync(task.ParentTaskId, actorId, ct);
        }
        return task;
    }

    public async Task<bool> DeleteAsync(long id, long actorId, CancellationToken ct)
    {
        var task = await db.Tasks.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (task is null)
            return false;
        var parentId = task.ParentTaskId;
        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);
        await RecalculateParentsAsync(parentId, actorId, ct);
        return true;
    }

    public async Task RecalculateParentsAsync(long? parentId, long actorId, CancellationToken ct)
    {
        var currentParentId = parentId;
        while (currentParentId is not null)
        {
            var parent = await db.Tasks
                .Include(x => x.Subtasks)
                .Include(x => x.History)
                .SingleOrDefaultAsync(x => x.Id == currentParentId, ct);
            if (parent is null)
                break;
                
            var progress = parent.Subtasks.Count == 0
                ? parent.Progress
                : parent.Subtasks.Average(x => x.Progress);
                
            if (Math.Abs(parent.Progress - progress) > 0.001)
            {
                var old = parent.Progress;
                parent.Progress = progress;
                parent.UpdatedAt = DateTimeOffset.UtcNow;
                AddHistory(parent, actorId, "progress", Serialize(old), Serialize(progress));
                await db.SaveChangesAsync(ct);
            }
            currentParentId = parent.ParentTaskId;
        }
    }

    private async Task<int> GetDepthAsync(long id, CancellationToken ct)
    {
        var depth = 0;
        var current = await db.Tasks.AsNoTracking().SingleAsync(x => x.Id == id, ct);
        while (current.ParentTaskId is not null)
        {
            depth++;
            current = await db.Tasks.AsNoTracking().SingleAsync(x => x.Id == current.ParentTaskId, ct);
        }
        return depth;
    }

    private static string[] NormalizeTags(IEnumerable<string> tags) =>
        tags?.Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? Array.Empty<string>();

    private static string? Serialize<T>(T value) =>
        value is null ? null : value is string s ? s : JsonSerializer.Serialize(value);

    private static void AddHistory(ProjectTask task, long actorId, string field, string? oldValue, string? newValue)
    {
        task.History ??= new List<TaskHistory>();
        task.History.Add(new TaskHistory
        {
            Task = task,
            UserId = actorId,
            Field = field,
            OldValue = oldValue,
            NewValue = newValue
        });
    }
}
