namespace TaskFlow.Domain;

/// <summary>A person who uses TaskFlow. Password handling arrives with auth in M2.</summary>
public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Member;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Project> OwnedProjects { get; set; } = new List<Project>();
}

/// <summary>A container that groups related work items.</summary>
public class Project
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid OwnerId { get; set; }
    public User? Owner { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkItem> WorkItems { get; set; } = new List<WorkItem>();
}

/// <summary>
/// A single unit of work on the board. Named WorkItem (not "Task") to avoid colliding with
/// System.Threading.Tasks.Task throughout the codebase.
/// </summary>
public class WorkItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public WorkItemStatus Status { get; set; } = WorkItemStatus.Todo;
    public WorkItemPriority Priority { get; set; } = WorkItemPriority.Medium;

    public Guid? AssigneeId { get; set; }
    public User? Assignee { get; set; }
    public DateTime? DueDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}

/// <summary>A discussion note attached to a work item.</summary>
public class Comment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid WorkItemId { get; set; }
    public WorkItem? WorkItem { get; set; }

    public Guid AuthorId { get; set; }
    public User? Author { get; set; }

    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Append-only record of every mutation in the system. Serves two purposes:
/// (1) an audit trail for regulated/high-security use, and
/// (2) the raw event source that the Python ETL pipeline transforms into analytics (M5).
/// Rows are never updated or deleted.
/// </summary>
public class ActivityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EntityType { get; set; } = string.Empty;   // e.g. "WorkItem"
    public Guid EntityId { get; set; }
    public string Action { get; set; } = string.Empty;       // e.g. "Created", "StatusChanged"
    public Guid? ActorId { get; set; }                       // who did it (set once auth lands)
    public string PayloadJson { get; set; } = "{}";          // change details as JSON
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
