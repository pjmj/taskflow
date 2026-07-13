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

// ---- Auth ----
public record RegisterRequest(string Name, string Email, string Password, UserRole? Role);
public record LoginRequest(string Email, string Password);
public record UserDto(Guid Id, string Name, string Email, UserRole Role);
public record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);

// ---- Analytics (read from the ETL-built analytics store; AsOf is the last ETL run) ----
public record ThroughputPoint(string Date, int TasksCreated, int TasksCompleted);
public record ThroughputResponse(string? AsOf, IReadOnlyList<ThroughputPoint> Points);

public record CycleTimeByProject(string ProjectName, double AverageCycleHours, int CompletedCount);
public record CycleTimeResponse(string? AsOf, double? OverallAverageCycleHours, int CompletedCount,
    int ReopenedCount, IReadOnlyList<CycleTimeByProject> ByProject);

public record WorkloadRow(string UserId, string UserName, int OpenTasks, int CompletedTasks);
public record WorkloadResponse(string? AsOf, IReadOnlyList<WorkloadRow> Users);

// ---- Users (directory) ----
// Minimal, non-sensitive projection so the UI can resolve assignee/author names and populate the
// assignee picker. Deliberately omits email and password hash.
public record UserSummaryDto(Guid Id, string Name, UserRole Role);
