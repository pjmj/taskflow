using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
public class WorkItemsController : ControllerBase
{
    private readonly IWorkItemService _items;
    public WorkItemsController(IWorkItemService items) => _items = items;

    /// <summary>List the tasks in a project, grouped-ready by status then priority.</summary>
    [HttpGet("api/projects/{projectId:guid}/tasks")]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<IReadOnlyList<WorkItemDto>>> GetByProject(Guid projectId, CancellationToken ct)
    {
        var items = await _items.GetByProjectAsync(projectId, ct);
        return items is null ? NotFound() : Ok(items);
    }

    /// <summary>Create a task within a project. Requires Member or above.</summary>
    [HttpPost("api/projects/{projectId:guid}/tasks")]
    [Authorize(Policy = AuthPolicies.WriteTasks)]
    public async Task<ActionResult<WorkItemDto>> Create(Guid projectId, CreateWorkItemRequest req, CancellationToken ct)
    {
        var created = await _items.CreateAsync(projectId, req, User.GetUserId(), ct);
        return created is null
            ? NotFound()
            : CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Get a single task by id.</summary>
    [HttpGet("api/tasks/{id:guid}")]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<WorkItemDto>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _items.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    /// <summary>Update all editable fields of a task. Requires Member or above.</summary>
    [HttpPut("api/tasks/{id:guid}")]
    [Authorize(Policy = AuthPolicies.WriteTasks)]
    public async Task<ActionResult<WorkItemDto>> Update(Guid id, UpdateWorkItemRequest req, CancellationToken ct)
    {
        var updated = await _items.UpdateAsync(id, req, User.GetUserId(), ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Move a task to a new status (the board's drag-and-drop action). Requires Member or above.</summary>
    [HttpPatch("api/tasks/{id:guid}/status")]
    [Authorize(Policy = AuthPolicies.WriteTasks)]
    public async Task<ActionResult<WorkItemDto>> UpdateStatus(Guid id, UpdateStatusRequest req, CancellationToken ct)
    {
        var updated = await _items.UpdateStatusAsync(id, req.Status, User.GetUserId(), ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a task. Requires Member or above.</summary>
    [HttpDelete("api/tasks/{id:guid}")]
    [Authorize(Policy = AuthPolicies.WriteTasks)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await _items.DeleteAsync(id, User.GetUserId(), ct) ? NoContent() : NotFound();
}
