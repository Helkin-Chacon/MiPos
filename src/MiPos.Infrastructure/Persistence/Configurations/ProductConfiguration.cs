using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    internal const string BusinessBarcodeIndexName = "ux_products_business_id_barcode";

    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(item => item.Id);

        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.BusinessId).HasColumnName("business_id");
        builder.Property<string>("Code").HasColumnName("code").HasColumnType("varchar").IsRequired(false);
        builder.Property<string>("Sku").HasColumnName("sku").HasColumnType("varchar").IsRequired(false);
        builder.Property(item => item.Barcode).HasColumnName("barcode").HasColumnType("varchar");
        builder.Property(item => item.CategoryId).HasColumnName("category_id");
        builder.Property(item => item.ProductTypeId).HasColumnName("product_type_id");
        builder.Property(item => item.Name).HasColumnName("name").HasColumnType("varchar").IsRequired();
        builder.Property(item => item.Description).HasColumnName("description").HasColumnType("varchar");
        builder.Property(item => item.ImagePath).HasColumnName("image_path").HasColumnType("varchar");
        builder.Property(item => item.UnitOfMeasureId).HasColumnName("unit_of_measure_id");
        builder.Property(item => item.Price).HasColumnName("price").HasPrecision(18, 4);
        builder.Property(item => item.TracksInventory).HasColumnName("tracks_inventory").HasDefaultValue(false);
        builder.Property(item => item.IsSellable).HasColumnName("is_sellable").HasDefaultValue(true);
        builder.Property(item => item.TaxCode).HasColumnName("tax_code").HasColumnType("varchar");
        builder.Property(item => item.TaxRate).HasColumnName("tax_rate").HasPrecision(7, 4);
        builder.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(item => item.DeletedAt).HasColumnName("deleted_at");
        builder.Property(item => item.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasAlternateKey(item => new { item.Id, item.BusinessId });
        builder.HasIndex(nameof(Product.BusinessId), "Code").IsUnique().HasDatabaseName("ux_products_business_id_code");
        builder.HasIndex(item => new { item.BusinessId, item.Barcode }).IsUnique().HasDatabaseName(BusinessBarcodeIndexName);

        builder.HasOne<Category>().WithMany()
            .HasForeignKey(item => new { item.CategoryId, item.BusinessId })
            .HasPrincipalKey(category => new { category.Id, category.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_products_category_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(item => item.ProductTypeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_products_product_type_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(item => item.UnitOfMeasureId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_products_unit_of_measure_id");
        builder.HasOne<Business>().WithMany().HasForeignKey(item => item.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_products_business_id");
    }
}
