namespace Matright.Api.Domain;

public sealed class PriceHistory
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public decimal PreviousPrice { get; set; }
    public decimal NewPrice { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string ChangedByUserId { get; set; } = string.Empty;
    public ApplicationUser ChangedByUser { get; set; } = null!;
}
