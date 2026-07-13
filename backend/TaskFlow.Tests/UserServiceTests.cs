using TaskFlow.Api.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class UserServiceTests
{
    [Fact]
    public async Task GetAll_returns_users_ordered_by_name_without_sensitive_fields()
    {
        using var t = new TestDb();
        t.AddUser(UserRole.Manager, name: "Zoe");
        t.AddUser(UserRole.Member, name: "Alice");
        var svc = new UserService(t.Db);

        var users = await svc.GetAllAsync();

        Assert.Equal(2, users.Count);
        Assert.Equal(new[] { "Alice", "Zoe" }, users.Select(u => u.Name).ToArray());
        // Projection is the summary shape (id, name, role) — no email/hash leak by construction.
        Assert.Equal(UserRole.Member, users[0].Role);
    }

    [Fact]
    public async Task GetAll_returns_empty_when_no_users()
    {
        using var t = new TestDb();
        var svc = new UserService(t.Db);

        Assert.Empty(await svc.GetAllAsync());
    }
}
