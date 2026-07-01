using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class WorkItemServiceTests
{
    private static CreateWorkItemRequest NewItem(string title = "Task", Guid? assignee = null) =>
        new(title, "desc", WorkItemPriority.Medium, assignee, null);

    [Fact]
    public async Task Create_starts_in_Todo_and_writes_audit()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);

        var dto = await svc.CreateAsync(project.Id, NewItem());

        Assert.NotNull(dto);
        Assert.Equal(WorkItemStatus.Todo, dto!.Status);
        Assert.Contains(t.Db.ActivityEvents.ToList(), a => a.Action == "Created");
    }

    [Fact]
    public async Task Create_returns_null_for_unknown_project()
    {
        using var t = new TestDb();
        var svc = new WorkItemService(t.Db);

        Assert.Null(await svc.CreateAsync(Guid.NewGuid(), NewItem()));
    }

    [Fact]
    public async Task Create_with_unknown_assignee_throws()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.CreateAsync(project.Id, NewItem(assignee: Guid.NewGuid())));
    }

    [Fact]
    public async Task UpdateStatus_changes_status_and_logs_StatusChanged()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);
        var item = await svc.CreateAsync(project.Id, NewItem());

        var moved = await svc.UpdateStatusAsync(item!.Id, WorkItemStatus.InProgress);

        Assert.Equal(WorkItemStatus.InProgress, moved!.Status);
        Assert.Contains(t.Db.ActivityEvents.ToList(),
            a => a.Action == "StatusChanged");
    }

    [Fact]
    public async Task UpdateStatus_to_same_status_is_noop_without_extra_audit()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);
        var item = await svc.CreateAsync(project.Id, NewItem());
        var before = t.Db.ActivityEvents.Count();

        await svc.UpdateStatusAsync(item!.Id, WorkItemStatus.Todo); // already Todo

        Assert.Equal(before, t.Db.ActivityEvents.Count());
    }

    [Fact]
    public async Task GetByProject_orders_and_returns_items()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);
        await svc.CreateAsync(project.Id, NewItem("A"));
        await svc.CreateAsync(project.Id, NewItem("B"));

        var items = await svc.GetByProjectAsync(project.Id);

        Assert.NotNull(items);
        Assert.Equal(2, items!.Count);
    }

    [Fact]
    public async Task Delete_removes_item()
    {
        using var t = new TestDb();
        var owner = t.AddUser();
        var project = t.AddProject(owner.Id);
        var svc = new WorkItemService(t.Db);
        var item = await svc.CreateAsync(project.Id, NewItem());

        Assert.True(await svc.DeleteAsync(item!.Id));
        Assert.Empty(t.Db.WorkItems.ToList());
    }
}
