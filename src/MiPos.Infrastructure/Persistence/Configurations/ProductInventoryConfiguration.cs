using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Inventory;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class ProductInventoryConfiguration : IEntityTypeConfiguration<ProductInventory>
{
    internal const string BusinessProductIndexName = "ux_product_inventory_business_product_shared";
    internal const string BusinessBranchProductIndexName = "ux_product_inventory_business_branch_product";

    public void Configure(EntityTypeBuilder<ProductInventory> builder)
    {
        builder.ToTable("product_inventory");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.Id, item.BusinessId });
        builder.HasIndex(item => new { item.BusinessId, item.BranchId, item.ProductId })
            .IsUnique().HasFilter("branch_id IS NOT NULL").HasDatabaseName(BusinessBranchProductIndexName);
        builder.HasIndex(item => new { item.BusinessId, item.ProductId })
            .IsUnique().HasFilter("branch_id IS NULL").HasDatabaseName(BusinessProductIndexName);

        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.BusinessId).HasColumnName("business_id");
        builder.Property(item => item.ProductId).HasColumnName("product_id");
        builder.Property(item => item.BranchId).HasColumnName("branch_id");
        builder.Property(item => item.TracksInventory).HasColumnName("tracks_inventory");
        builder.Property(item => item.CurrentQuantity).HasColumnName("current_quantity").HasPrecision(18, 4).HasDefaultValue(0m);
        builder.Property(item => item.ReservedQuantity).HasColumnName("reserved_quantity").HasPrecision(18, 4).HasDefaultValue(0m);
        builder.Property(item => item.MinimumQuantity).HasColumnName("minimum_quantity").HasPrecision(18, 4);
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(item => item.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasOne<Business>().WithMany().HasForeignKey(item => item.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_product_inventory_business_id");
        builder.HasOne<Product>().WithMany().HasForeignKey(item => new { item.ProductId, item.BusinessId })
            .HasPrincipalKey(product => new { product.Id, product.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_product_inventory_product_id");
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => new { item.BranchId, item.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_product_inventory_branch_id");
    }
}
