using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskFlow.Infrastructure;

/// <summary>
/// Used only by the `dotnet ef` tooling at design time (creating/applying migrations).
/// Defaults to SQLite so migrations can be generated with no external database running.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskFlowDbContext>
{
    public TaskFlowDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlite("Data Source=taskflow_design.db")
            .Options;
        return new TaskFlowDbContext(options);
    }
}
