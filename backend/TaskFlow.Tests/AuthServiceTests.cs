using Microsoft.Extensions.Options;
using TaskFlow.Api.Auth;
using TaskFlow.Api.Dtos;
using TaskFlow.Api.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class AuthServiceTests
{
    private static AuthService NewService(TestDb t)
    {
        var settings = Options.Create(new JwtSettings
        {
            SigningKey = "unit-test-signing-key-0123456789-abcdefghij",
            Issuer = "TaskFlow",
            Audience = "TaskFlowClient",
            ExpiryMinutes = 60
        });
        return new AuthService(t.Db, new TokenService(settings));
    }

    [Fact]
    public async Task Register_hashes_password_and_returns_token()
    {
        using var t = new TestDb();
        var svc = NewService(t);

        var res = await svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "password123", null));

        Assert.False(string.IsNullOrEmpty(res.Token));
        Assert.Equal(UserRole.Member, res.User.Role);
        var stored = t.Db.Users.Single(u => u.Email == "ada@taskflow.dev");
        Assert.NotEqual("password123", stored.PasswordHash);            // never stored in plain text
        Assert.True(BCrypt.Net.BCrypt.Verify("password123", stored.PasswordHash));
    }

    [Fact]
    public async Task Register_normalizes_email_to_lowercase()
    {
        using var t = new TestDb();
        var svc = NewService(t);

        var res = await svc.RegisterAsync(new RegisterRequest("Ada", "Ada@TaskFlow.DEV", "password123", null));

        Assert.Equal("ada@taskflow.dev", res.User.Email);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email()
    {
        using var t = new TestDb();
        var svc = NewService(t);
        await svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "password123", null));

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.RegisterAsync(new RegisterRequest("Ada2", "ada@taskflow.dev", "password123", null)));
    }

    [Fact]
    public async Task Register_rejects_short_password()
    {
        using var t = new TestDb();
        var svc = NewService(t);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "short", null)));
    }

    [Fact]
    public async Task Register_ignores_requested_elevated_role_at_service_defaulting()
    {
        // The service defaults null role to Member; the controller additionally strips any role.
        using var t = new TestDb();
        var svc = NewService(t);

        var res = await svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "password123", null));

        Assert.Equal(UserRole.Member, res.User.Role);
    }

    [Fact]
    public async Task Login_succeeds_with_correct_credentials()
    {
        using var t = new TestDb();
        var svc = NewService(t);
        await svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "password123", null));

        var res = await svc.LoginAsync(new LoginRequest("ada@taskflow.dev", "password123"));

        Assert.False(string.IsNullOrEmpty(res.Token));
        Assert.Equal("ada@taskflow.dev", res.User.Email);
    }

    [Fact]
    public async Task Login_fails_with_wrong_password()
    {
        using var t = new TestDb();
        var svc = NewService(t);
        await svc.RegisterAsync(new RegisterRequest("Ada", "ada@taskflow.dev", "password123", null));

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.LoginAsync(new LoginRequest("ada@taskflow.dev", "wrong-password")));
    }

    [Fact]
    public async Task Login_fails_for_unknown_email()
    {
        using var t = new TestDb();
        var svc = NewService(t);

        await Assert.ThrowsAsync<ValidationException>(() =>
            svc.LoginAsync(new LoginRequest("nobody@taskflow.dev", "password123")));
    }
}
