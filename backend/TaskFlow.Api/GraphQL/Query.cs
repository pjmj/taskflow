using HotChocolate.Authorization;
using TaskFlow.Api.Auth;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.GraphQL;

/// <summary>
/// The GraphQL read model, served at <c>/graphql</c> alongside the REST API. It exposes the same
/// data as REST but lets a client fetch a nested graph (project → tasks → comments/assignee) in a
/// single request. Each resolver returns an <see cref="IQueryable{T}"/> so the <c>[UseProjection]</c>
/// middleware translates the client's selection set into a single EF Core SQL query — the
/// REST-vs-GraphQL design talking point.
///
/// Reads require an authenticated user (Viewer and above), mirroring the REST
/// <see cref="AuthPolicies.ReadAccess"/> policy. Writes are intentionally REST-only, where audit
/// logging and validation live in the service layer.
/// </summary>
[Authorize(Policy = AuthPolicies.ReadAccess)]
public class Query
{
    /// <summary>All projects. Supports GraphQL filtering and sorting over the projected query.</summary>
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Project> GetProjects(TaskFlowDbContext db) => db.Projects;

    /// <summary>A single project by id, with any nested selection resolved via projection.</summary>
    [UseSingleOrDefault]
    [UseProjection]
    public IQueryable<Project> GetProject(Guid id, TaskFlowDbContext db) =>
        db.Projects.Where(p => p.Id == id);

    /// <summary>A single work item (task) by id, including its comments and people.</summary>
    [UseSingleOrDefault]
    [UseProjection]
    public IQueryable<WorkItem> GetWorkItem(Guid id, TaskFlowDbContext db) =>
        db.WorkItems.Where(w => w.Id == id);
}
