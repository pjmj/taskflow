using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;
    public ProjectsController(IProjectService projects) => _projects = projects;

    /// <summary>List all projects with their task counts.</summary>
    [HttpGet]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> GetAll(CancellationToken ct) =>
        Ok(await _projects.GetAllAsync(ct));

    /// <summary>Get a single project by id.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id, CancellationToken ct)
    {
        var project = await _projects.GetByIdAsync(id, ct);
        return project is null ? NotFound() : Ok(project);
    }

    /// <summary>Create a new project. Requires Manager or Admin.</summary>
    [HttpPost]
    [Authorize(Policy = AuthPolicies.ManageProjects)]
    public async Task<ActionResult<ProjectDto>> Create(CreateProjectRequest req, CancellationToken ct)
    {
        var created = await _projects.CreateAsync(req, User.GetUserId(), ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Update an existing project. Requires Manager or Admin.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthPolicies.ManageProjects)]
    public async Task<ActionResult<ProjectDto>> Update(Guid id, UpdateProjectRequest req, CancellationToken ct)
    {
        var updated = await _projects.UpdateAsync(id, req, User.GetUserId(), ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    /// <summary>Delete a project (cascades to its tasks and comments). Requires Manager or Admin.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AuthPolicies.ManageProjects)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        await _projects.DeleteAsync(id, User.GetUserId(), ct) ? NoContent() : NotFound();
}
