namespace TaskFlow.Infrastructure.Analytics;

// Read-only projections of the tables produced by the Python ETL (etl/pipeline.py) in analytics.db.
// These are keyless: the API only ever reads and aggregates them; the ETL owns the schema.

public class TaskCycleFact
{
    public string TaskId { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public string Title { get; set; } = "";
    public string CreatedAt { get; set; } = "";
    public string? CompletedAt { get; set; }
    public double? CycleHours { get; set; }
    public long WasReopened { get; set; }
}

public class DailyThroughput
{
    public string Date { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public long TasksCreated { get; set; }
    public long TasksCompleted { get; set; }
}

public class UserWorkload
{
    public string UserId { get; set; } = "";
    public string UserName { get; set; } = "";
    public long OpenTasks { get; set; }
    public long CompletedTasks { get; set; }
    public string AsOf { get; set; } = "";
}

public class EtlMetadata
{
    public string LastRunAt { get; set; } = "";
}
