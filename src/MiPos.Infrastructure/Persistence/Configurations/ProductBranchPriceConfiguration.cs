using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class ProductBranchPriceConfiguration : IEntityTypeConfiguration<ProductBranchPrice>
{
    public void Configure(EntityTypeBuilder<ProductBranchPrice> builder)
    {
        builder.ToTable("product_branch_prices");
        builder.HasKey(price => new { price.BusinessId, price.ProductId, price.BranchId });

        builder.Property(price => price.BusinessId).HasColumnName("business_id");
        builder.Property(price => price.ProductId).HasColumnName("product_id");
        builder.Property(price => price.BranchId).HasColumnName("branch_id");
        builder.Property(price => price.Price).HasColumnName("price").HasPrecision(18, 4);

        builder.HasOne<Product>().WithMany().HasForeignKey(price => new { price.ProductId, price.BusinessId })
            .HasPrincipalKey(product => new { product.Id, product.BusinessId }).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Branch>().WithMany().HasForeignKey(price => new { price.BranchId, price.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId }).OnDelete(DeleteBehavior.NoAction);
    }
}
