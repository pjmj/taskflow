using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Dtos;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

public interface IWorkItemService
{
    Task<IReadOnlyList<WorkItemDto>?> GetByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<WorkItemDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<WorkItemDto?> CreateAsync(Guid projectId, CreateWorkItemRequest req, Guid? actorId = null, CancellationToken ct = default);
    Task<WorkItemDto?> UpdateAsync(Guid id, UpdateWorkItemRequest req, Guid? actorId = null, CancellationToken ct = default);
    Task<WorkItemDto?> UpdateStatusAsync(Guid id, WorkItemStatus status, Guid? actorId = null, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, Guid? actorId = null, CancellationToken ct = default);
}

public class WorkItemService : IWorkItemService
{
    private readonly TaskFlowDbContext _db;
    public WorkItemService(TaskFlowDbContext db) => _db = db;

    public async Task<IReadOnlyList<WorkItemDto>?> GetByProjectAsync(Guid projectId, CancellationToken ct = default)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return null;
        return await _db.WorkItems
            .Where(w => w.ProjectId == projectId)
            .OrderBy(w => w.Status).ThenByDescending(w => w.Priority)
            .Select(w => new WorkItemDto(w.Id, w.ProjectId, w.Title, w.Description, w.Status,
                w.Priority, w.AssigneeId, w.DueDate, w.CreatedAt, w.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<WorkItemDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var w = await _db.WorkItems.FirstOrDefaultAsync(x => x.Id == id, ct);
        return w?.ToDto();
    }

    public async Task<WorkItemDto?> CreateAsync(Guid projectId, CreateWorkItemRequest req, Guid? actorId = null, CancellationToken ct = default)
    {
        if (!await _db.Projects.AnyAsync(p => p.Id == projectId, ct)) return null;
        if (string.IsNullOrWhiteSpace(req.Title))
            throw new ValidationException("Task title is required.");
        await ValidateAssigneeAsync(req.AssigneeId, ct);

        var item = new WorkItem
        {
            ProjectId = projectId,
            Title = req.Title.Trim(),
            Description = req.Description ?? "",
            Priority = req.Priority,
            AssigneeId = req.AssigneeId,
            DueDate = req.DueDate,
            Status = WorkItemStatus.Todo
        };
        _db.WorkItems.Add(item);
        ActivityLogger.Record(_db, nameof(WorkItem), item.Id, "Created", actorId,
            new { item.Title, item.Priority });
        await _db.SaveChangesAsync(ct);
        return item.ToDto();
    }

    public async Task<WorkItemDto?> UpdateAsync(Guid id, UpdateWorkItemRequest req, Guid? actorId = null, CancellationToken ct = default)
    {
        var item = await _db.WorkItems.FirstOrDefaultAsync(w => w.Id == id, ct);
        if (item is null) return null;
        if (string.IsNullOrWhiteSpace(req.Title))
            throw new ValidationException("Task title is required.");
        await ValidateAssigneeAsync(req.AssigneeId, ct);

        var statusChanged = item.Status != req.Status;
        item.Title = req.Title.Trim();
        item.Description = req.Description ?? "";
        item.Priority = req.Priority;
        item.AssigneeId = req.AssigneeId;
        item.DueDate = req.DueDate;
        item.Status = req.Status;
        item.UpdatedAt = DateTime.UtcNow;

        ActivityLogger.Record(_db, nameof(WorkItem), item.Id, "Updated", actorId,
            new { item.Title, item.Status, item.Priority });
        if (statusChanged)
            ActivityLogger.Record(_db, nameof(WorkItem), item.Id, "StatusChanged", actorId,
                new { NewStatus = item.Status.ToString() });
        await _db.SaveChangesAsync(ct);
        return item.ToDto();
    }

    public async Task<WorkItemDto?> UpdateStatusAsync(Guid id, WorkItemStatus status, Guid? actorId = null, CancellationToken ct = default)
    {
        var item = await _db.WorkItems.FirstOrDefaultAsync(w => w.Id == id, ct);
        if (item is null) return null;
        if (item.Status == status) return item.ToDto();

        item.Status = status;
        item.UpdatedAt = DateTime.UtcNow;
        ActivityLogger.Record(_db, nameof(WorkItem), item.Id, "StatusChanged", actorId,
            new { NewStatus = status.ToString() });
        await _db.SaveChangesAsync(ct);
        return item.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, Guid? actorId = null, CancellationToken ct = default)
    {
        var item = await _db.WorkItems.FirstOrDefaultAsync(w => w.Id == id, ct);
        if (item is null) return false;

        _db.WorkItems.Remove(item);
        ActivityLogger.Record(_db, nameof(WorkItem), id, "Deleted", actorId);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private async Task ValidateAssigneeAsync(Guid? assigneeId, CancellationToken ct)
    {
        if (assigneeId is Guid a && !await _db.Users.AnyAsync(u => u.Id == a, ct))
            throw new ValidationException("Assignee does not exist.");
    }
}
