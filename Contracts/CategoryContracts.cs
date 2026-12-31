namespace Matright.Api.Contracts;

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record CreateCategoryRequest(string? Name);

public sealed record UpdateCategoryRequest(string? Name, bool? IsActive);
