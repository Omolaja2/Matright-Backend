using Matright.Api.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Matright.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<PriceHistory> PriceHistories => Set<PriceHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.DisplayName).HasMaxLength(120).IsRequired();
            entity.Property(u => u.IsActive).HasDefaultValue(true);
            entity.Property(u => u.CreatedAtUtc).HasDefaultValueSql("now()");
            entity.HasIndex(u => u.IsActive);
        });

        builder.Entity<Category>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Id).ValueGeneratedOnAdd();
            entity.Property(c => c.Name).HasMaxLength(120).IsRequired();
            entity.Property(c => c.NormalizedName).HasMaxLength(120).IsRequired();
            entity.Property(c => c.IsActive).HasDefaultValue(true);
            entity.Property(c => c.CreatedAtUtc).HasDefaultValueSql("now()");
            entity.HasIndex(c => c.NormalizedName).IsUnique();
        });

        builder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).ValueGeneratedOnAdd();
            entity.Property(p => p.Name).HasMaxLength(120).IsRequired();
            entity.Property(p => p.NormalizedName).HasMaxLength(120).IsRequired();
            entity.Property(p => p.Price).HasColumnType("numeric(12,2)");
            entity.Property(p => p.Description).HasMaxLength(1000);
            entity.Property(p => p.IsAvailable).HasDefaultValue(true);
            entity.Property(p => p.IsDeleted).HasDefaultValue(false);
            entity.Property(p => p.CreatedAtUtc).HasDefaultValueSql("now()");
            entity.Property(p => p.UpdatedAtUtc).HasDefaultValueSql("now()").IsConcurrencyToken();
            entity.HasIndex(p => new { p.IsDeleted, p.NormalizedName });
            entity.HasIndex(p => p.CategoryId);
            entity.HasIndex(p => p.IsAvailable);
            entity.HasQueryFilter(p => !p.IsDeleted);

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.CreatedByUser)
                .WithMany(u => u.CreatedProducts)
                .HasForeignKey(p => p.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.UpdatedByUser)
                .WithMany(u => u.UpdatedProducts)
                .HasForeignKey(p => p.UpdatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PriceHistory>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Id).ValueGeneratedOnAdd();
            entity.Property(h => h.PreviousPrice).HasColumnType("numeric(12,2)");
            entity.Property(h => h.NewPrice).HasColumnType("numeric(12,2)");
            entity.Property(h => h.ChangedAtUtc).HasDefaultValueSql("now()");
            entity.HasIndex(h => new { h.ProductId, h.ChangedAtUtc });
            entity.HasQueryFilter(h => !h.Product.IsDeleted);
            entity.HasOne(h => h.Product)
                .WithMany(p => p.PriceHistories)
                .HasForeignKey(h => h.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(h => h.ChangedByUser)
                .WithMany(u => u.PriceChanges)
                .HasForeignKey(h => h.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
