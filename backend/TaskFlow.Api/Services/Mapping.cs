using TaskFlow.Api.Dtos;
using TaskFlow.Domain;

namespace TaskFlow.Api.Services;

/// <summary>Maps domain entities to the DTOs returned by the API.</summary>
internal static class Mapping
{
    public static ProjectDto ToDto(this Project p) =>
        new(p.Id, p.Name, p.Description, p.OwnerId, p.CreatedAt, p.WorkItems?.Count ?? 0);

    public static WorkItemDto ToDto(this WorkItem w) =>
        new(w.Id, w.ProjectId, w.Title, w.Description, w.Status, w.Priority,
            w.AssigneeId, w.DueDate, w.CreatedAt, w.UpdatedAt);

    public static CommentDto ToDto(this Comment c) =>
        new(c.Id, c.WorkItemId, c.AuthorId, c.Body, c.CreatedAt);
}
