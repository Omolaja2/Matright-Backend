namespace Matright.Api.Contracts;

public sealed record StaffAccountResponse(
    string Id,
    string UserName,
    string? Email,
    string DisplayName,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);

public sealed record CreateStaffRequest(
    string? UserName,
    string? DisplayName,
    string? Email,
    string? Password);

public sealed record UpdateStaffStatusRequest(bool IsActive);

public sealed record ResetStaffPasswordRequest(string? NewPassword);
