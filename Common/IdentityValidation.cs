using Matright.Api.Common;
using Microsoft.AspNetCore.Identity;

namespace Matright.Api.Common;

public static class IdentityValidation
{
    public static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var errors = new Dictionary<string, string[]>();
        foreach (var error in result.Errors)
        {
            var field = error.Code switch
            {
                "DuplicateUserName" or "InvalidUserName" => "userName",
                "DuplicateEmail" or "InvalidEmail" => "email",
                var code when code.StartsWith("Password", StringComparison.Ordinal) => "password",
                _ => "identity"
            };

            errors.TryGetValue(field, out var existing);
            errors[field] = [.. existing ?? [], error.Description];
        }

        throw new ApiValidationException(errors);
    }
}
