using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _users;
    public UsersController(IUserService users) => _users = users;

    /// <summary>
    /// List all users as a lightweight directory (id, name, role). Available to any authenticated
    /// user so the UI can resolve assignee/author names and offer an assignee picker. Returns no
    /// sensitive fields (email, password hash); user *management* remains an Admin-only concern.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = AuthPolicies.ReadAccess)]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll(CancellationToken ct) =>
        Ok(await _users.GetAllAsync(ct));
}
