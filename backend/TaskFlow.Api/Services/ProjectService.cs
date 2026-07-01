using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Dtos;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetAllAsync(CancellationToken ct = default);
    Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ProjectDto> CreateAsync(CreateProjectRequest req, Guid? actorId = null, CancellationToken ct = default);
    Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectRequest req, Guid? actorId = null, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, Guid? actorId = null, CancellationToken ct = default);
}

public class ProjectService : IProjectService
{
    private readonly TaskFlowDbContext _db;
    public ProjectService(TaskFlowDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectDto>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Projects
            .Include(p => p.WorkItems)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new ProjectDto(p.Id, p.Name, p.Description, p.OwnerId, p.CreatedAt, p.WorkItems.Count))
            .ToListAsync(ct);

    public async Task<ProjectDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var p = await _db.Projects.Include(x => x.WorkItems).FirstOrDefaultAsync(x => x.Id == id, ct);
        return p is null ? null : p.ToDto();
    }

    public async Task<ProjectDto> CreateAsync(CreateProjectRequest req, Guid? actorId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new ValidationException("Project name is required.");
        if (!await _db.Users.AnyAsync(u => u.Id == req.OwnerId, ct))
            throw new ValidationException("Owner does not exist.");

        var project = new Project { Name = req.Name.Trim(), Description = req.Description ?? "", OwnerId = req.OwnerId };
        _db.Projects.Add(project);
        ActivityLogger.Record(_db, nameof(Project), project.Id, "Created", actorId, new { project.Name });
        await _db.SaveChangesAsync(ct);
        return project.ToDto();
    }

    public async Task<ProjectDto?> UpdateAsync(Guid id, UpdateProjectRequest req, Guid? actorId = null, CancellationToken ct = default)
    {
        var project = await _db.Projects.Include(p => p.WorkItems).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return null;
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new ValidationException("Project name is required.");

        project.Name = req.Name.Trim();
        project.Description = req.Description ?? "";
        ActivityLogger.Record(_db, nameof(Project), project.Id, "Updated", actorId, new { project.Name });
        await _db.SaveChangesAsync(ct);
        return project.ToDto();
    }

    public async Task<bool> DeleteAsync(Guid id, Guid? actorId = null, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (project is null) return false;

        _db.Projects.Remove(project);
        ActivityLogger.Record(_db, nameof(Project), id, "Deleted", actorId);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
