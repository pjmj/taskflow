namespace TaskFlow.Domain;

/// <summary>Access level for a user. Enforced server-side on every endpoint (see M2).</summary>
public enum UserRole
{
    Viewer = 0,
    Member = 1,
    Manager = 2,
    Admin = 3
}

/// <summary>The workflow stage of a work item, matching the Kanban board columns.</summary>
public enum WorkItemStatus
{
    Todo = 0,
    InProgress = 1,
    InReview = 2,
    Done = 3
}

/// <summary>Relative importance of a work item.</summary>
public enum WorkItemPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Critical = 3
}
