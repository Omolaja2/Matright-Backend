using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Matright.Api.Common;
using Matright.Api.Contracts;
using Matright.Api.Data;
using Matright.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Matright.Api.Endpoints;

public static class ProductEndpoints
{
    private const string Currency = "NGN";

    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/products").WithTags("Products");

        group.MapGet("", ListAsync)
            .RequireAuthorization()
            .WithName("GetProducts");

        group.MapGet("/{id:guid}", GetAsync)
            .RequireAuthorization()
            .WithName("GetProduct");

        group.MapGet("/{id:guid}/price-history", GetPriceHistoryAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("GetProductPriceHistory");

        group.MapPost("", CreateAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("CreateProduct");

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("UpdateProduct");

        group.MapPatch("/{id:guid}/availability", UpdateAvailabilityAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("UpdateProductAvailability");

        group.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("DeleteProduct");

        return routes;
    }

    private static async Task<IResult> ListAsync(
        AppDbContext db,
        string? search,
        Guid? categoryId,
        bool? isAvailable,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToUpperInvariant();
            query = query.Where(p => p.NormalizedName.Contains(normalized));
        }

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (isAvailable.HasValue)
            query = query.Where(p => p.IsAvailable == isAvailable.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductResponse(
                p.Id,
                p.Name,
                p.Price,
                Currency,
                p.CategoryId,
                p.Category != null ? p.Category.Name : null,
                p.Description,
                p.IsAvailable,
                p.CreatedAtUtc,
                p.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return Results.Ok(new PagedResponse<ProductResponse>(
            items,
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize)));
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
            throw new NotFoundException("Product not found.");

        return Results.Ok(ToResponse(product));
    }

    private static async Task<IResult> GetPriceHistoryAsync(
        Guid id,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await db.Products.AnyAsync(p => p.Id == id, cancellationToken))
            throw new NotFoundException("Product not found.");

        var history = await db.PriceHistories
            .AsNoTracking()
            .Where(h => h.ProductId == id)
            .OrderByDescending(h => h.ChangedAtUtc)
            .Select(h => new PriceHistoryResponse(
                h.Id,
                h.ProductId,
                h.PreviousPrice,
                h.NewPrice,
                h.ChangedAtUtc,
                h.ChangedByUserId,
                h.ChangedByUser.DisplayName))
            .ToListAsync(cancellationToken);

        return Results.Ok(history);
    }

    private static async Task<IResult> CreateAsync(
        CreateProductRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var name = RequestValidator.ValidateName(request.Name);
        var price = RequestValidator.ValidatePrice(request.Price);
        var description = RequestValidator.ValidateDescription(request.Description);

        if (request.CategoryId.HasValue)
            await EnsureActiveCategoryAsync(db, request.CategoryId.Value, cancellationToken);

        var actorId = GetActorId(principal);
        var now = DateTime.UtcNow;
        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Price = price,
            CategoryId = request.CategoryId,
            Description = description,
            IsAvailable = true,
            IsDeleted = false,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            CreatedByUserId = actorId
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        var categoryName = await GetCategoryNameAsync(db, product.CategoryId, cancellationToken);
        return Results.Created($"/api/products/{product.Id}", ToResponse(product, categoryName));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
            throw new NotFoundException("Product not found.");

        if (request.ExpectedUpdatedAtUtc.HasValue &&
            product.UpdatedAtUtc != request.ExpectedUpdatedAtUtc.Value)
            throw new ConflictException("Product was modified by another user. Reload and try again.");

        var name = RequestValidator.ValidateName(request.Name);
        var price = RequestValidator.ValidatePrice(request.Price);
        var description = RequestValidator.ValidateDescription(request.Description);

        if (request.CategoryId.HasValue)
            await EnsureActiveCategoryAsync(db, request.CategoryId.Value, cancellationToken);

        var actorId = GetActorId(principal);
        var now = DateTime.UtcNow;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if (product.Price != price)
        {
            db.PriceHistories.Add(new PriceHistory
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                PreviousPrice = product.Price,
                NewPrice = price,
                ChangedAtUtc = now,
                ChangedByUserId = actorId
            });
        }

        product.Name = name;
        product.NormalizedName = name.ToUpperInvariant();
        product.Price = price;
        product.CategoryId = request.CategoryId;
        product.Description = description;
        product.UpdatedAtUtc = now;
        product.UpdatedByUserId = actorId;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var categoryName = await GetCategoryNameAsync(db, product.CategoryId, cancellationToken);
        return Results.Ok(ToResponse(product, categoryName));
    }

    private static async Task<IResult> UpdateAvailabilityAsync(
        Guid id,
        UpdateAvailabilityRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
            throw new NotFoundException("Product not found.");

        product.IsAvailable = request.IsAvailable;
        product.UpdatedAtUtc = DateTime.UtcNow;
        product.UpdatedByUserId = GetActorId(principal);

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(ToResponse(product));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
            throw new NotFoundException("Product not found.");

        product.IsDeleted = true;
        product.IsAvailable = false;
        product.UpdatedAtUtc = DateTime.UtcNow;
        product.UpdatedByUserId = GetActorId(principal);

        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task EnsureActiveCategoryAsync(
        AppDbContext db,
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        var active = await db.Categories
            .AnyAsync(c => c.Id == categoryId && c.IsActive, cancellationToken);

        if (!active)
            throw new ApiValidationException("categoryId", "Category must exist and be active.");
    }

    private static async Task<string?> GetCategoryNameAsync(
        AppDbContext db,
        Guid? categoryId,
        CancellationToken cancellationToken)
        => categoryId is null
            ? null
            : await db.Categories.AsNoTracking()
                .Where(c => c.Id == categoryId.Value)
                .Select(c => (string?)c.Name)
                .FirstOrDefaultAsync(cancellationToken);

    private static string GetActorId(ClaimsPrincipal principal)
        => principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException();

    private static ProductResponse ToResponse(Product product, string? categoryName = null)
        => new(
            product.Id,
            product.Name,
            product.Price,
            Currency,
            product.CategoryId,
            categoryName ?? product.Category?.Name,
            product.Description,
            product.IsAvailable,
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
}
