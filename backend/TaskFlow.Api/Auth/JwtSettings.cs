namespace TaskFlow.Api.Auth;

/// <summary>Bound from the "Jwt" configuration section. The signing key must come from a secret
/// store in production; the value in appsettings is for local development only.</summary>
public class JwtSettings
{
    public string Issuer { get; set; } = "TaskFlow";
    public string Audience { get; set; } = "TaskFlowClient";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 120;
}
