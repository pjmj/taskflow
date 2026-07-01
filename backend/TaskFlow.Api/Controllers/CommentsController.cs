using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
public class CommentsController : ControllerBase
{
    private readonly ICommentService _comments;
    public CommentsController(ICommentService comments) => _comments = comments;

    /// <summary>List the comments on a task, oldest first.</summary>
    [HttpGet("api/tasks/{taskId:guid}/comments")]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> GetByWorkItem(Guid taskId, CancellationToken ct)
    {
        var comments = await _comments.GetByWorkItemAsync(taskId, ct);
        return comments is null ? NotFound() : Ok(comments);
    }

    /// <summary>Add a comment to a task.</summary>
    [HttpPost("api/tasks/{taskId:guid}/comments")]
    public async Task<ActionResult<CommentDto>> Add(Guid taskId, CreateCommentRequest req, CancellationToken ct)
    {
        var created = await _comments.AddAsync(taskId, req, actorId: null, ct);
        return created is null ? NotFound() : Ok(created);
    }
}
