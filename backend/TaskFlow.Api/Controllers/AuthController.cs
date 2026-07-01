using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Register a new account. Self-registration is granted the Member role.</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req, CancellationToken ct)
    {
        // Prevent self-service privilege escalation: ignore any elevated role in the request.
        var safe = req with { Role = null };
        return Ok(await _auth.RegisterAsync(safe, ct));
    }

    /// <summary>Exchange email + password for a JWT.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(req, ct));

    /// <summary>Return the currently authenticated user (verifies a token is valid).</summary>
    [Authorize]
    [HttpGet("me")]
    public ActionResult<UserDto> Me()
    {
        var id = User.GetUserId();
        if (id is null) return Unauthorized();
        return Ok(new
        {
            Id = id,
            Name = User.Identity?.Name,
            Role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
        });
    }
}
