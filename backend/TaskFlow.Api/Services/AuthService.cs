using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Domain;
using TaskFlow.Infrastructure;

namespace TaskFlow.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    private readonly TaskFlowDbContext _db;
    private readonly ITokenService _tokens;

    public AuthService(TaskFlowDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            throw new ValidationException("Name is required.");
        if (string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'))
            throw new ValidationException("A valid email is required.");
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 8)
            throw new ValidationException("Password must be at least 8 characters.");

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ValidationException("An account with that email already exists.");

        var user = new User
        {
            Name = req.Name.Trim(),
            Email = email,
            // Self-registration defaults to Member; elevated roles are granted by an Admin.
            Role = req.Role ?? UserRole.Member,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password)
        };
        _db.Users.Add(user);
        ActivityLogger.Record(_db, nameof(User), user.Id, "Registered", user.Id, new { user.Email });
        await _db.SaveChangesAsync(ct);

        return BuildResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var email = (req.Email ?? "").Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

        // Same error whether the email is unknown or the password is wrong, to avoid leaking
        // which accounts exist.
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            throw new ValidationException("Invalid email or password.");

        return BuildResponse(user);
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expiresAt) = _tokens.CreateToken(user);
        return new AuthResponse(token, expiresAt,
            new UserDto(user.Id, user.Name, user.Email, user.Role));
    }
}
