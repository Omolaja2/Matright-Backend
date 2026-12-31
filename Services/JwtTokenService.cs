using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Matright.Api.Configuration;
using Matright.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Matright.Api.Services;

public interface IJwtTokenService
{
    Task<(string Token, DateTime ExpiresAtUtc)> CreateAsync(ApplicationUser user);
}

public sealed class JwtTokenService(
    UserManager<ApplicationUser> userManager,
    IOptions<AuthSettings> options) : IJwtTokenService
{
    public async Task<(string Token, DateTime ExpiresAtUtc)> CreateAsync(ApplicationUser user)
    {
        var jwt = options.Value.Jwt;
        var roles = await userManager.GetRolesAsync(user);
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(jwt.ExpiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
            new("displayName", user.DisplayName),
            new("securityStamp", user.SecurityStamp ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }
}
