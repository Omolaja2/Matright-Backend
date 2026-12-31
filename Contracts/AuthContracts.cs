namespace Matright.Api.Contracts;

public sealed record LoginRequest(string? UserName, string? Password);

public sealed record RegisterRequest(
    string? Email,
    string? DisplayName,
    string? Password);

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserProfile User);

public sealed record UserProfile(
    string Id,
    string UserName,
    string? Email,
    string DisplayName,
    string Role,
    bool IsActive);
