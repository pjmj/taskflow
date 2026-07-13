using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Services;
using TaskFlow.Infrastructure.Analytics;

namespace TaskFlow.Tests;

/// <summary>
/// Tests for <see cref="AnalyticsService"/> over an in-memory SQLite database shaped like the ETL
/// output. Verifies the read-side aggregation and — importantly — the graceful behavior when the
/// analytics store has not been built yet.
/// </summary>
public class AnalyticsServiceTests
{
    /// <summary>An in-memory analytics DB. Pass createTables:false to simulate "ETL never ran".</summary>
    private sealed class AnalyticsTestDb : IDisposable
    {
        private readonly SqliteConnection _conn;
        public AnalyticsDbContext Db { get; }

        public AnalyticsTestDb(bool createTables = true)
        {
            _conn = new SqliteConnection("DataSource=:memory:");
            _conn.Open();
            if (createTables)
            {
                Exec("CREATE TABLE fact_task_cycle (task_id TEXT, project_id TEXT, project_name TEXT, title TEXT, created_at TEXT, completed_at TEXT, cycle_hours REAL, was_reopened INTEGER)");
                Exec("CREATE TABLE agg_daily_throughput (date TEXT, project_id TEXT, project_name TEXT, tasks_created INTEGER, tasks_completed INTEGER)");
                Exec("CREATE TABLE agg_user_workload (user_id TEXT, user_name TEXT, open_tasks INTEGER, completed_tasks INTEGER, as_of TEXT)");
                Exec("CREATE TABLE etl_metadata (last_run_at TEXT)");
            }
            var options = new DbContextOptionsBuilder<AnalyticsDbContext>().UseSqlite(_conn).Options;
            Db = new AnalyticsDbContext(options);
        }

        public void Exec(string sql)
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        public void Dispose()
        {
            Db.Dispose();
            _conn.Dispose();
        }
    }

    [Fact]
    public async Task Throughput_sums_projects_per_day_and_respects_days_window()
    {
        using var t = new AnalyticsTestDb();
        var today = DateTime.UtcNow.Date.ToString("yyyy-MM-dd");
        var longAgo = DateTime.UtcNow.Date.AddDays(-100).ToString("yyyy-MM-dd");
        // Same day, two projects -> should be summed.
        t.Exec($"INSERT INTO agg_daily_throughput VALUES ('{today}','P1','Alpha',2,1)");
        t.Exec($"INSERT INTO agg_daily_throughput VALUES ('{today}','P2','Beta',3,0)");
        t.Exec($"INSERT INTO agg_daily_throughput VALUES ('{longAgo}','P1','Alpha',9,9)");
        t.Exec("INSERT INTO etl_metadata VALUES ('2026-07-01 12:00:00')");
        var svc = new AnalyticsService(t.Db);

        var result = await svc.GetThroughputAsync(days: 30);

        Assert.Equal("2026-07-01 12:00:00", result.AsOf);
        var point = Assert.Single(result.Points); // the 100-day-old row is outside the 30-day window
        Assert.Equal(today, point.Date);
        Assert.Equal(5, point.TasksCreated);
        Assert.Equal(1, point.TasksCompleted);
    }

    [Fact]
    public async Task CycleTime_averages_and_counts_reopened()
    {
        using var t = new AnalyticsTestDb();
        t.Exec("INSERT INTO fact_task_cycle VALUES ('T1','P1','Alpha','a','2026-01-01','2026-01-01',10.0,0)");
        t.Exec("INSERT INTO fact_task_cycle VALUES ('T2','P1','Alpha','b','2026-01-01','2026-01-02',20.0,1)");
        t.Exec("INSERT INTO etl_metadata VALUES ('2026-07-01 12:00:00')");
        var svc = new AnalyticsService(t.Db);

        var result = await svc.GetCycleTimeAsync();

        Assert.Equal(2, result.CompletedCount);
        Assert.Equal(15.0, result.OverallAverageCycleHours);
        Assert.Equal(1, result.ReopenedCount);
        var proj = Assert.Single(result.ByProject);
        Assert.Equal("Alpha", proj.ProjectName);
        Assert.Equal(15.0, proj.AverageCycleHours);
    }

    [Fact]
    public async Task Workload_maps_rows()
    {
        using var t = new AnalyticsTestDb();
        t.Exec("INSERT INTO agg_user_workload VALUES ('U1','Alice',3,7,'2026-07-01 12:00:00')");
        t.Exec("INSERT INTO etl_metadata VALUES ('2026-07-01 12:00:00')");
        var svc = new AnalyticsService(t.Db);

        var result = await svc.GetWorkloadAsync();

        var row = Assert.Single(result.Users);
        Assert.Equal("Alice", row.UserName);
        Assert.Equal(3, row.OpenTasks);
        Assert.Equal(7, row.CompletedTasks);
    }

    [Fact]
    public async Task Missing_analytics_store_degrades_gracefully()
    {
        using var t = new AnalyticsTestDb(createTables: false); // simulate: ETL never ran
        var svc = new AnalyticsService(t.Db);

        var throughput = await svc.GetThroughputAsync(days: 30);
        var cycle = await svc.GetCycleTimeAsync();
        var workload = await svc.GetWorkloadAsync();

        Assert.Null(throughput.AsOf);
        Assert.Empty(throughput.Points);
        Assert.Null(cycle.AsOf);
        Assert.Equal(0, cycle.CompletedCount);
        Assert.Empty(workload.Users);
    }
}
