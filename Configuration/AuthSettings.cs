namespace Matright.Api.Configuration;

public sealed class AuthSettings
{
    public const string SectionName = "Auth";

    public JwtSettings Jwt { get; init; } = new();
    public CorsSettings Cors { get; init; } = new();
}

public sealed class JwtSettings
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int ExpiryMinutes { get; init; } = 60;
}

public sealed class CorsSettings
{
    public string[] AllowedOrigins { get; init; } = [];
}
