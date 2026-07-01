using TaskFlow.Domain;

namespace TaskFlow.Api.Dtos;

// ---- Projects ----
public record ProjectDto(Guid Id, string Name, string Description, Guid OwnerId,
    DateTime CreatedAt, int WorkItemCount);
public record CreateProjectRequest(string Name, string Description, Guid OwnerId);
public record UpdateProjectRequest(string Name, string Description);

// ---- Work items ----
public record WorkItemDto(Guid Id, Guid ProjectId, string Title, string Description,
    WorkItemStatus Status, WorkItemPriority Priority, Guid? AssigneeId, DateTime? DueDate,
    DateTime CreatedAt, DateTime UpdatedAt);
public record CreateWorkItemRequest(string Title, string Description,
    WorkItemPriority Priority, Guid? AssigneeId, DateTime? DueDate);
public record UpdateWorkItemRequest(string Title, string Description,
    WorkItemPriority Priority, Guid? AssigneeId, DateTime? DueDate, WorkItemStatus Status);
public record UpdateStatusRequest(WorkItemStatus Status);

// ---- Comments ----
public record CommentDto(Guid Id, Guid WorkItemId, Guid AuthorId, string Body, DateTime CreatedAt);
public record CreateCommentRequest(Guid AuthorId, string Body);
