using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Tests;

/// <summary>
/// Builds an isolated in-memory SQLite database per test. The connection is kept open for the
/// lifetime of the context (closing it would drop the in-memory database). Using real SQLite
/// (rather than the EF in-memory provider) means the tests exercise actual relational behavior
/// like constraints and cascades.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public TaskFlowDbContext Db { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseSqlite(_connection)
            .Options;
        Db = new TaskFlowDbContext(options);
        Db.Database.EnsureCreated();
    }

    /// <summary>Adds a user and returns it, for arranging tests.</summary>
    public User AddUser(UserRole role = UserRole.Member, string? name = null)
    {
        var user = new User
        {
            Name = name ?? $"User-{Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@taskflow.test",
            Role = role
        };
        Db.Users.Add(user);
        Db.SaveChanges();
        return user;
    }

    /// <summary>Adds a project owned by the given user.</summary>
    public Project AddProject(Guid ownerId, string name = "Test Project")
    {
        var project = new Project { Name = name, OwnerId = ownerId };
        Db.Projects.Add(project);
        Db.SaveChanges();
        return project;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
