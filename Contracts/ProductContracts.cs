using Matright.Api.Common;

namespace Matright.Api.Contracts;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    string Currency,
    Guid? CategoryId,
    string? CategoryName,
    string? Description,
    bool IsAvailable,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record CreateProductRequest(
    string? Name,
    decimal Price,
    Guid? CategoryId,
    string? Description);

public sealed record UpdateProductRequest(
    string? Name,
    decimal Price,
    Guid? CategoryId,
    string? Description,
    DateTime? ExpectedUpdatedAtUtc = null);

public sealed record UpdateAvailabilityRequest(bool IsAvailable);

public sealed record PriceHistoryResponse(
    Guid Id,
    Guid ProductId,
    decimal PreviousPrice,
    decimal NewPrice,
    DateTime ChangedAtUtc,
    string ChangedByUserId,
    string ChangedByName);
