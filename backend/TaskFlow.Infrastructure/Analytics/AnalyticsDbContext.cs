using Microsoft.EntityFrameworkCore;

namespace TaskFlow.Infrastructure.Analytics;

/// <summary>
/// Read-only EF Core context over the analytics database produced by the Python ETL. It maps the
/// ETL's snake_case tables to keyless entities. This context is <b>never migrated</b> — the ETL is
/// the sole owner of the analytics schema; the API only reads from it.
/// </summary>
public class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options) { }

    public DbSet<TaskCycleFact> TaskCycleFacts => Set<TaskCycleFact>();
    public DbSet<DailyThroughput> DailyThroughput => Set<DailyThroughput>();
    public DbSet<UserWorkload> UserWorkloads => Set<UserWorkload>();
    public DbSet<EtlMetadata> EtlMetadata => Set<EtlMetadata>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<TaskCycleFact>(e =>
        {
            e.HasNoKey().ToTable("fact_task_cycle");
            e.Property(x => x.TaskId).HasColumnName("task_id");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.ProjectName).HasColumnName("project_name");
            e.Property(x => x.Title).HasColumnName("title");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.Property(x => x.CycleHours).HasColumnName("cycle_hours");
            e.Property(x => x.WasReopened).HasColumnName("was_reopened");
        });

        b.Entity<DailyThroughput>(e =>
        {
            e.HasNoKey().ToTable("agg_daily_throughput");
            e.Property(x => x.Date).HasColumnName("date");
            e.Property(x => x.ProjectId).HasColumnName("project_id");
            e.Property(x => x.ProjectName).HasColumnName("project_name");
            e.Property(x => x.TasksCreated).HasColumnName("tasks_created");
            e.Property(x => x.TasksCompleted).HasColumnName("tasks_completed");
        });

        b.Entity<UserWorkload>(e =>
        {
            e.HasNoKey().ToTable("agg_user_workload");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.UserName).HasColumnName("user_name");
            e.Property(x => x.OpenTasks).HasColumnName("open_tasks");
            e.Property(x => x.CompletedTasks).HasColumnName("completed_tasks");
            e.Property(x => x.AsOf).HasColumnName("as_of");
        });

        b.Entity<EtlMetadata>(e =>
        {
            e.HasNoKey().ToTable("etl_metadata");
            e.Property(x => x.LastRunAt).HasColumnName("last_run_at");
        });
    }
}
