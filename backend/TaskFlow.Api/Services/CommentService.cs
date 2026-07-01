using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Dtos;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>?> GetByWorkItemAsync(Guid workItemId, CancellationToken ct = default);
    Task<CommentDto?> AddAsync(Guid workItemId, CreateCommentRequest req, Guid? actorId = null, CancellationToken ct = default);
}

public class CommentService : ICommentService
{
    private readonly TaskFlowDbContext _db;
    public CommentService(TaskFlowDbContext db) => _db = db;

    public async Task<IReadOnlyList<CommentDto>?> GetByWorkItemAsync(Guid workItemId, CancellationToken ct = default)
    {
        if (!await _db.WorkItems.AnyAsync(w => w.Id == workItemId, ct)) return null;
        return await _db.Comments
            .Where(c => c.WorkItemId == workItemId)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new CommentDto(c.Id, c.WorkItemId, c.AuthorId, c.Body, c.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<CommentDto?> AddAsync(Guid workItemId, CreateCommentRequest req, Guid? actorId = null, CancellationToken ct = default)
    {
        if (!await _db.WorkItems.AnyAsync(w => w.Id == workItemId, ct)) return null;
        if (string.IsNullOrWhiteSpace(req.Body))
            throw new ValidationException("Comment body is required.");
        if (!await _db.Users.AnyAsync(u => u.Id == req.AuthorId, ct))
            throw new ValidationException("Author does not exist.");

        var comment = new Comment
        {
            WorkItemId = workItemId,
            AuthorId = req.AuthorId,
            Body = req.Body.Trim()
        };
        _db.Comments.Add(comment);
        ActivityLogger.Record(_db, nameof(Comment), comment.Id, "Created", actorId ?? req.AuthorId,
            new { comment.WorkItemId });
        await _db.SaveChangesAsync(ct);
        return comment.ToDto();
    }
}
