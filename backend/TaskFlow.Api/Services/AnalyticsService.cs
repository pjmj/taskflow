using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Dtos;
using TaskFlow.Infrastructure.Analytics;

namespace TaskFlow.Api.Services;

public interface IAnalyticsService
{
    Task<ThroughputResponse> GetThroughputAsync(int days, CancellationToken ct = default);
    Task<CycleTimeResponse> GetCycleTimeAsync(CancellationToken ct = default);
    Task<WorkloadResponse> GetWorkloadAsync(CancellationToken ct = default);
}

/// <summary>
/// Serves the precomputed analytics tables built by the Python ETL. The analytics store is external
/// to the app's lifecycle, so every method degrades gracefully: if the ETL has never run (missing
/// database or tables), it returns an empty payload with <c>AsOf = null</c> rather than throwing —
/// the dashboard then shows an empty state prompting the user to run the pipeline.
///
/// Result sets are small (aggregated per day/project/user), so rows are pulled into memory and
/// grouped there; this keeps the code provider-agnostic and avoids translating GROUP BY over the
/// keyless read entities.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    private readonly AnalyticsDbContext _db;
    public AnalyticsService(AnalyticsDbContext db) => _db = db;

    public async Task<ThroughputResponse> GetThroughputAsync(int days, CancellationToken ct = default)
    {
        var (asOf, rows) = await LoadAsync(_db.DailyThroughput, ct);
        if (rows is null) return new ThroughputResponse(null, Array.Empty<ThroughputPoint>());

        var cutoff = DateTime.UtcNow.Date.AddDays(-Math.Max(days, 1)).ToString("yyyy-MM-dd");
        var points = rows
            .Where(r => string.CompareOrdinal(r.Date, cutoff) >= 0)
            .GroupBy(r => r.Date)
            .Select(g => new ThroughputPoint(g.Key,
                (int)g.Sum(x => x.TasksCreated), (int)g.Sum(x => x.TasksCompleted)))
            .OrderBy(p => p.Date)
            .ToList();
        return new ThroughputResponse(asOf, points);
    }

    public async Task<CycleTimeResponse> GetCycleTimeAsync(CancellationToken ct = default)
    {
        var (asOf, rows) = await LoadAsync(_db.TaskCycleFacts, ct);
        if (rows is null) return new CycleTimeResponse(null, null, 0, 0, Array.Empty<CycleTimeByProject>());

        var withCycle = rows.Where(r => r.CycleHours.HasValue).ToList();
        var overall = withCycle.Count > 0 ? Math.Round(withCycle.Average(r => r.CycleHours!.Value), 1) : (double?)null;
        var reopened = rows.Count(r => r.WasReopened != 0);
        var byProject = withCycle
            .GroupBy(r => r.ProjectName)
            .Select(g => new CycleTimeByProject(g.Key,
                Math.Round(g.Average(x => x.CycleHours!.Value), 1), g.Count()))
            .OrderByDescending(p => p.AverageCycleHours)
            .ToList();
        return new CycleTimeResponse(asOf, overall, withCycle.Count, reopened, byProject);
    }

    public async Task<WorkloadResponse> GetWorkloadAsync(CancellationToken ct = default)
    {
        var (asOf, rows) = await LoadAsync(_db.UserWorkloads, ct);
        if (rows is null) return new WorkloadResponse(null, Array.Empty<WorkloadRow>());

        var users = rows
            .Select(r => new WorkloadRow(r.UserId, r.UserName, (int)r.OpenTasks, (int)r.CompletedTasks))
            .OrderByDescending(u => u.OpenTasks + u.CompletedTasks)
            .ToList();
        return new WorkloadResponse(asOf, users);
    }

    /// <summary>
    /// Materializes a table plus the ETL "data as of" timestamp, returning <c>(null, null)</c> when
    /// the analytics store isn't there yet (missing file/tables surface as a <see cref="SqliteException"/>).
    /// </summary>
    private async Task<(string? asOf, List<T>? rows)> LoadAsync<T>(DbSet<T> set, CancellationToken ct)
        where T : class
    {
        try
        {
            var rows = await set.AsNoTracking().ToListAsync(ct);
            var meta = await _db.EtlMetadata.AsNoTracking().FirstOrDefaultAsync(ct);
            return (meta?.LastRunAt, rows);
        }
        catch (SqliteException)
        {
            return (null, null);
        }
    }
}
