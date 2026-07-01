using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
public class CommentsController : ControllerBase
{
    private readonly ICommentService _comments;
    public CommentsController(ICommentService comments) => _comments = comments;

    /// <summary>List the comments on a task, oldest first.</summary>
    [HttpGet("api/tasks/{taskId:guid}/comments")]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> GetByWorkItem(Guid taskId, CancellationToken ct)
    {
        var comments = await _comments.GetByWorkItemAsync(taskId, ct);
        return comments is null ? NotFound() : Ok(comments);
    }

    /// <summary>Add a comment to a task. Requires Member or above.</summary>
    [HttpPost("api/tasks/{taskId:guid}/comments")]
    [Authorize(Policy = AuthPolicies.WriteTasks)]
    public async Task<ActionResult<CommentDto>> Add(Guid taskId, CreateCommentRequest req, CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();
        // The author is always the authenticated user; ignore any AuthorId supplied by the client.
        var created = await _comments.AddAsync(taskId, req with { AuthorId = userId.Value }, userId, ct);
        return created is null ? NotFound() : Ok(created);
    }
}
