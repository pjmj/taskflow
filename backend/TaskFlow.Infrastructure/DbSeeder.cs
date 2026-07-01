using TaskFlow.Domain;

namespace TaskFlow.Infrastructure;

/// <summary>
/// Seeds a small, realistic dataset for local development and demos. Idempotent: it only seeds
/// when the database has no users. Deterministic GUIDs make the seeded rows easy to reference.
/// </summary>
public static class DbSeeder
{
    /// <summary>Shared password for all seeded demo accounts (local development only).</summary>
    public const string DemoPassword = "Password123!";

    public static void Seed(TaskFlowDbContext db)
    {
        if (db.Users.Any()) return;

        var hash = BCrypt.Net.BCrypt.HashPassword(DemoPassword);
        var maya = new User { Name = "Maya Chen", Email = "maya@taskflow.dev", Role = UserRole.Manager, PasswordHash = hash };
        var devon = new User { Name = "Devon Park", Email = "devon@taskflow.dev", Role = UserRole.Member, PasswordHash = hash };
        var priya = new User { Name = "Priya Rao", Email = "priya@taskflow.dev", Role = UserRole.Viewer, PasswordHash = hash };
        var sam = new User { Name = "Sam Ortiz", Email = "sam@taskflow.dev", Role = UserRole.Admin, PasswordHash = hash };
        db.Users.AddRange(maya, devon, priya, sam);

        var project = new Project
        {
            Name = "Website Relaunch",
            Description = "Rebuild the marketing site with a new design system.",
            OwnerId = maya.Id
        };
        db.Projects.Add(project);

        var items = new List<WorkItem>
        {
            new() { ProjectId = project.Id, Title = "Audit current pages", Description = "Inventory existing content.",
                    Status = WorkItemStatus.Done, Priority = WorkItemPriority.Medium, AssigneeId = devon.Id },
            new() { ProjectId = project.Id, Title = "Design system spike", Description = "Evaluate component libraries.",
                    Status = WorkItemStatus.InReview, Priority = WorkItemPriority.High, AssigneeId = devon.Id },
            new() { ProjectId = project.Id, Title = "Build home page", Description = "Implement the new hero + nav.",
                    Status = WorkItemStatus.InProgress, Priority = WorkItemPriority.High, AssigneeId = devon.Id },
            new() { ProjectId = project.Id, Title = "Set up analytics", Description = "Wire up event tracking.",
                    Status = WorkItemStatus.Todo, Priority = WorkItemPriority.Low },
            new() { ProjectId = project.Id, Title = "Accessibility pass", Description = "WCAG AA review of all pages.",
                    Status = WorkItemStatus.Todo, Priority = WorkItemPriority.Critical },
        };
        db.WorkItems.AddRange(items);

        db.Comments.Add(new Comment
        {
            WorkItemId = items[2].Id,
            AuthorId = maya.Id,
            Body = "Let's make sure the hero works on mobile first."
        });

        db.ActivityEvents.Add(new ActivityEvent
        {
            EntityType = "Project",
            EntityId = project.Id,
            Action = "Seeded",
            ActorId = sam.Id,
            PayloadJson = "{\"note\":\"initial demo data\"}"
        });

        db.SaveChanges();
    }
}
