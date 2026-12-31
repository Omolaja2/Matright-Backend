using System.ComponentModel.DataAnnotations;
using Matright.Api.Common;
using Matright.Api.Contracts;
using Matright.Api.Domain;
using Microsoft.AspNetCore.Identity;

namespace Matright.Api.Endpoints;

public static class StaffEndpoints
{
    public static IEndpointRouteBuilder MapStaffEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/staff")
            .WithTags("Staff")
            .RequireAuthorization("AdminOnly");

        group.MapGet("", ListAsync).WithName("GetStaff");
        group.MapPost("", CreateAsync).WithName("CreateStaff");
        group.MapPatch("/{id}/status", UpdateStatusAsync).WithName("UpdateStaffStatus");
        group.MapPost("/{id}/reset-password", ResetPasswordAsync).WithName("ResetStaffPassword");

        return routes;
    }

    private static async Task<IResult> ListAsync(UserManager<ApplicationUser> userManager)
    {
        var staff = await userManager.GetUsersInRoleAsync(Roles.Staff);
        var accounts = staff
            .OrderBy(u => u.DisplayName)
            .Select(ToResponse)
            .ToList();

        return Results.Ok(accounts);
    }

    private static async Task<IResult> CreateAsync(
        CreateStaffRequest request,
        UserManager<ApplicationUser> userManager)
    {
        var userName = RequestValidator.ValidateName(request.UserName, "userName");
        if (userName.Any(char.IsWhiteSpace))
            throw new ApiValidationException("userName", "Username cannot contain spaces.");

        var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
            ? userName
            : RequestValidator.ValidateName(request.DisplayName, "displayName");

        var email = ValidateOptionalEmail(request.Email);
        ValidatePassword(request.Password);

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            DisplayName = displayName,
            IsActive = true,
            EmailConfirmed = email is not null,
            CreatedAtUtc = DateTime.UtcNow
        };

        IdentityValidation.EnsureSucceeded(await userManager.CreateAsync(user, request.Password!));
        IdentityValidation.EnsureSucceeded(await userManager.AddToRoleAsync(user, Roles.Staff));

        return Results.Created($"/api/admin/staff/{user.Id}", ToResponse(user));
    }

    private static async Task<IResult> UpdateStatusAsync(
        string id,
        UpdateStaffStatusRequest request,
        UserManager<ApplicationUser> userManager)
    {
        var user = await GetStaffUserAsync(userManager, id);

        user.IsActive = request.IsActive;
        IdentityValidation.EnsureSucceeded(await userManager.UpdateAsync(user));
        IdentityValidation.EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));

        return Results.Ok(ToResponse(user));
    }

    private static async Task<IResult> ResetPasswordAsync(
        string id,
        ResetStaffPasswordRequest request,
        UserManager<ApplicationUser> userManager)
    {
        var user = await GetStaffUserAsync(userManager, id);
        ValidatePassword(request.NewPassword);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        IdentityValidation.EnsureSucceeded(
            await userManager.ResetPasswordAsync(user, token, request.NewPassword!));
        IdentityValidation.EnsureSucceeded(await userManager.UpdateSecurityStampAsync(user));

        return Results.NoContent();
    }

    private static async Task<ApplicationUser> GetStaffUserAsync(
        UserManager<ApplicationUser> userManager,
        string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null || !await userManager.IsInRoleAsync(user, Roles.Staff))
            throw new NotFoundException("Staff account not found.");

        return user;
    }

    private static string? ValidateOptionalEmail(string? email)
    {
        var trimmed = email?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;

        if (trimmed.Length > 256 || !new EmailAddressAttribute().IsValid(trimmed))
            throw new ApiValidationException("email", "A valid email address is required.");

        return trimmed;
    }

    private static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ApiValidationException("password", "Password is required.");
    }

    private static StaffAccountResponse ToResponse(ApplicationUser user)
        => new(
            user.Id,
            user.UserName ?? string.Empty,
            user.Email,
            user.DisplayName,
            user.IsActive,
            user.CreatedAtUtc,
            user.LastLoginAtUtc);
}
