using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class CommentServiceTests
{
    private static async Task<(TestDb t, Guid workItemId, User author)> ArrangeAsync()
    {
        var t = new TestDb();
        var author = t.AddUser();
        var project = t.AddProject(author.Id);
        var item = await new WorkItemService(t.Db).CreateAsync(project.Id,
            new CreateWorkItemRequest("Task", "d", WorkItemPriority.Low, null, null));
        return (t, item!.Id, author);
    }

    [Fact]
    public async Task Add_persists_comment_and_returns_dto()
    {
        var (t, workItemId, author) = await ArrangeAsync();
        using var _ = t;
        var svc = new CommentService(t.Db);

        var dto = await svc.AddAsync(workItemId, new CreateCommentRequest(author.Id, "Looks good"));

        Assert.NotNull(dto);
        Assert.Equal("Looks good", dto!.Body);
        Assert.Equal(workItemId, dto.WorkItemId);
    }

    [Fact]
    public async Task Add_returns_null_for_unknown_work_item()
    {
        using var t = new TestDb();
        var author = t.AddUser();
        var svc = new CommentService(t.Db);

        var dto = await svc.AddAsync(Guid.NewGuid(), new CreateCommentRequest(author.Id, "hi"));

        Assert.Null(dto);
    }

    [Fact]
    public async Task Add_with_blank_body_throws()
    {
        var (t, workItemId, author) = await ArrangeAsync();
        using var _ = t;
        var svc = new CommentService(t.Db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.AddAsync(workItemId, new CreateCommentRequest(author.Id, "   ")));
    }

    [Fact]
    public async Task Add_with_unknown_author_throws()
    {
        var (t, workItemId, _) = await ArrangeAsync();
        using var _dispose = t;
        var svc = new CommentService(t.Db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.AddAsync(workItemId, new CreateCommentRequest(Guid.NewGuid(), "hi")));
    }

    [Fact]
    public async Task GetByWorkItem_returns_comments_oldest_first()
    {
        var (t, workItemId, author) = await ArrangeAsync();
        using var _ = t;
        var svc = new CommentService(t.Db);
        await svc.AddAsync(workItemId, new CreateCommentRequest(author.Id, "first"));
        await svc.AddAsync(workItemId, new CreateCommentRequest(author.Id, "second"));

        var comments = await svc.GetByWorkItemAsync(workItemId);

        Assert.NotNull(comments);
        Assert.Equal(2, comments!.Count);
        Assert.Equal("first", comments[0].Body);
    }
}
