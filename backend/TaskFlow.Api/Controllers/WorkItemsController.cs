using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
public class WorkItemsController : ControllerBase
{
    private readonly IWorkItemService _items;
    public WorkItemsController(IWorkItemService items) => _items = items;

    /// <summary>List the tasks in a project, grouped-ready by status then priority.</summary>
    [HttpGet("api/projects/{projectId:guid}/tasks")]
    public async Task<ActionResult<IReadOnlyList<WorkItemDto>>> GetByProject(Guid projectId, CancellationToken ct)
    {
        var items = await _items.GetByProjectAsync(projectId, ct);
        return items is null ? NotFound() : Ok(items);
    }

    /// <summary>Create a task within a project.</summary>
    [HttpPost("api/projects/{projectId:guid}/tasks")]
    public async Task<ActionResult<WorkItemDto>> Create(Guid projectId, CreateWorkItemRequest req, CancellationToken ct)
    {
        var created = await _items.CreateAsync(projectId, req, actorId: null, ct);
        return created is null
            ? NotFound()
            : CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Get a single task by id.</summary>
    [HttpGet("api/tasks/{id:guid}")]
    public async Task<ActionResult<WorkItemDto>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Update all editable fields of a task.</summary>
    [HttpPut("api/tasks/{id:guid}")]
    public async Task<ActionResult<WorkItemDto>> Update(Guid id, UpdateWorkItemRequest req, CancellationToken ct)
    {
        var updated = await _items.UpdateAsync(id, req, actorId: null, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Move a task to a new status (the board's drag-and-drop action).</summary>
    [HttpPatch("api/tasks/{id:guid}/status")]
    public async Task<ActionResult<WorkItemDto>> UpdateStatus(Guid id, UpdateStatusRequest req, CancellationToken ct)
    {
        var updated = await _items.UpdateStatusAsync(id, req.Status, actorId: null, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a task.</summary>
    [HttpDelete("api/tasks/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await _items.DeleteAsync(id, actorId: null, ct) ? NoContent() : NotFound();
}
