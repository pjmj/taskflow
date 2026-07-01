using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class ProjectServiceTests
{
    [Fact]
    public async Task Create_persists_project_and_writes_audit_event()
    {
        using var t = new TestDb();
        var owner = t.AddUser(UserRole.Manager);
        var svc = new ProjectService(t.Db);

        var dto = await svc.CreateAsync(new CreateProjectRequest("Website Relaunch", "desc", owner.Id));

        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal("Website Relaunch", dto.Name);
        var audit = Assert.Single(t.Db.ActivityEvents.ToList());
        Assert.Equal("Created", audit.Action);
        Assert.Equal(nameof(Project), audit.EntityType);
    }

    [Fact]
    public async Task Create_with_blank_name_throws_validation()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var svc = new ProjectService(t.Db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.CreateAsync(new CreateProjectRequest("  ", "", owner.Id)));
    }

    [Fact]
    public async Task Create_with_unknown_owner_throws_validation()
    {
        using var t = new TestDb();
        var svc = new ProjectService(t.Db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.CreateAsync(new CreateProjectRequest("X", "", Guid.NewGuid())));
    }

    [Fact]
    public async Task Update_changes_fields_and_returns_dto()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id, "Old");
        var svc = new ProjectService(t.Db);

        var updated = await svc.UpdateAsync(project.Id, new UpdateProjectRequest("New", "New desc"));

        Assert.NotNull(updated);
        Assert.Equal("New", updated!.Name);
        Assert.Equal("New desc", updated.Description);
    }

    [Fact]
    public async Task Update_returns_null_when_missing()
    {
        using var t = new TestDb();
        var svc = new ProjectService(t.Db);

        var result = await svc.UpdateAsync(Guid.NewGuid(), new UpdateProjectRequest("N", "d"));

        Assert.Null(result);
    }

    [Fact]
    public async Task Delete_removes_project_and_returns_true()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new ProjectService(t.Db);

        var ok = await svc.DeleteAsync(project.Id);

        Assert.True(ok);
        Assert.Empty(t.Db.Projects.ToList());
    }

    [Fact]
    public async Task GetById_returns_null_for_unknown_id()
    {
        using var t = new TestDb();
        var svc = new ProjectService(t.Db);

        Assert.Null(await svc.GetByIdAsync(Guid.NewGuid()));
    }
}
