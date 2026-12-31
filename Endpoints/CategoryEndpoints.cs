using Matright.Api.Common;
using Matright.Api.Contracts;
using Matright.Api.Data;
using Matright.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Matright.Api.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/categories").WithTags("Categories");

        group.MapGet("", ListAsync)
            .RequireAuthorization()
            .WithName("GetCategories");

        group.MapPost("", CreateAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("CreateCategory");

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization("AdminOnly")
            .WithName("UpdateCategory");

        return routes;
    }

    private static async Task<IResult> ListAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.IsActive, c.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return Results.Ok(categories);
    }

    private static async Task<IResult> CreateAsync(
        CreateCategoryRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var name = RequestValidator.ValidateName(request.Name);
        var normalized = name.ToUpperInvariant();

        if (await db.Categories.AnyAsync(c => c.NormalizedName == normalized, cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = name,
            NormalizedName = normalized,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/categories/{category.Id}",
            new CategoryResponse(category.Id, category.Name, category.IsActive, category.CreatedAtUtc));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateCategoryRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
            throw new NotFoundException("Category not found.");

        var name = RequestValidator.ValidateName(request.Name);
        var normalized = name.ToUpperInvariant();

        if (await db.Categories.AnyAsync(
                c => c.NormalizedName == normalized && c.Id != id,
                cancellationToken))
            throw new ConflictException("A category with this name already exists.");

        category.Name = name;
        category.NormalizedName = normalized;
        if (request.IsActive.HasValue)
            category.IsActive = request.IsActive.Value;

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new CategoryResponse(
            category.Id, category.Name, category.IsActive, category.CreatedAtUtc));
    }
}
