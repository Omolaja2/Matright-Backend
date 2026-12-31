using Microsoft.AspNetCore.Identity;

namespace Matright.Api.Domain;

public sealed class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public ICollection<Product> CreatedProducts { get; set; } = new List<Product>();
    public ICollection<Product> UpdatedProducts { get; set; } = new List<Product>();
    public ICollection<PriceHistory> PriceChanges { get; set; } = new List<PriceHistory>();
}
