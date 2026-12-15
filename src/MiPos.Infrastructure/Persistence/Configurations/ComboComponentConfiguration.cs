using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class ComboComponentConfiguration : IEntityTypeConfiguration<ComboComponent>
{
    public void Configure(EntityTypeBuilder<ComboComponent> builder)
    {
        builder.ToTable("combo_components", table =>
            table.HasCheckConstraint("ck_combo_components_quantity", "quantity > 0"));
        builder.HasKey(component => component.Id);

        builder.Property(component => component.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(component => component.BusinessId).HasColumnName("business_id");
        builder.Property(component => component.ComboId).HasColumnName("combo_id");
        builder.Property(component => component.ProductId).HasColumnName("product_id");
        builder.Property(component => component.Quantity).HasColumnName("quantity").HasPrecision(18, 4);
        builder.Property(component => component.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(component => component.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(component => component.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(component => component.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasIndex(component => new { component.Id, component.BusinessId }).IsUnique();
        builder.HasIndex(component => new { component.BusinessId, component.ComboId, component.ProductId }).IsUnique();

        builder.HasOne<Product>().WithMany()
            .HasForeignKey(component => new { component.ComboId, component.BusinessId })
            .HasPrincipalKey(product => new { product.Id, product.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_combo_components_combo_id");
        builder.HasOne<Product>().WithMany()
            .HasForeignKey(component => new { component.ProductId, component.BusinessId })
            .HasPrincipalKey(product => new { product.Id, product.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_combo_components_product_id");
        builder.HasOne<Business>().WithMany().HasForeignKey(component => component.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_combo_components_business_id");
    }
}
