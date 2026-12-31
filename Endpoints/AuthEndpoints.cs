using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Matright.Api.Common;
using Matright.Api.Contracts;
using Matright.Api.Data;
using Matright.Api.Domain;
using Matright.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Matright.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting("register")
            .WithName("Register");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("login")
            .WithName("Login");

        group.MapPost("/logout", () => Results.NoContent())
            .RequireAuthorization()
            .WithName("Logout");

        group.MapGet("/me", GetMeAsync)
            .RequireAuthorization()
            .WithName("GetMe");

        return routes;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IJwtTokenService tokenService,
        AppDbContext db)
    {
        if ((await userManager.GetUsersInRoleAsync(Roles.Admin)).Count > 0)
            throw new ConflictException("An administrator account already exists.");

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 || !new EmailAddressAttribute().IsValid(email))
            throw new ApiValidationException("email", "A valid email address is required.");

        var displayName = RequestValidator.ValidateName(request.DisplayName, "displayName");
        if (string.IsNullOrEmpty(request.Password))
            throw new ApiValidationException("password", "Password is required.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            DisplayName = displayName,
            IsActive = true,
            EmailConfirmed = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        IdentityValidation.EnsureSucceeded(await userManager.CreateAsync(user, request.Password));

        if (!await roleManager.RoleExistsAsync(Roles.Admin))
            await roleManager.CreateAsync(new IdentityRole(Roles.Admin));

        IdentityValidation.EnsureSucceeded(await userManager.AddToRoleAsync(user, Roles.Admin));

        var (accessToken, expiresAtUtc) = await tokenService.CreateAsync(user);
        user.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var profile = new UserProfile(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email,
            user.DisplayName,
            Roles.Admin,
            user.IsActive);

        return Results.Created("/api/auth/login", new LoginResponse(accessToken, expiresAtUtc, profile));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<ApplicationUser> userManager,
        IJwtTokenService tokenService,
        AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
            return Results.Unauthorized();

        var identifier = request.UserName.Trim();
        var user = await userManager.FindByNameAsync(identifier)
            ?? await userManager.FindByEmailAsync(identifier);

        if (user is null || !user.IsActive || !await userManager.CheckPasswordAsync(user, request.Password))
            return Results.Unauthorized();

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? Roles.Staff;
        var (accessToken, expiresAtUtc) = await tokenService.CreateAsync(user);

        user.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var profile = new UserProfile(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email,
            user.DisplayName,
            role,
            user.IsActive);

        return Results.Ok(new LoginResponse(accessToken, expiresAtUtc, profile));
    }

    private static async Task<IResult> GetMeAsync(
        ClaimsPrincipal principal,
        UserManager<ApplicationUser> userManager)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null)
            return Results.Unauthorized();

        var user = await userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive)
            return Results.Unauthorized();

        var role = (await userManager.GetRolesAsync(user)).FirstOrDefault() ?? Roles.Staff;
        return Results.Ok(new UserProfile(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email,
            user.DisplayName,
            role,
            user.IsActive));
    }
}
