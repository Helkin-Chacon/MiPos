using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Sales;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable("sale_items");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.Id, item.BusinessId });
        builder.HasIndex(item => new { item.BusinessId, item.SaleId, item.LineNumber }).IsUnique();

        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.BusinessId).HasColumnName("business_id");
        builder.Property(item => item.SaleId).HasColumnName("sale_id");
        builder.Property(item => item.ProductId).HasColumnName("product_id");
        builder.Property(item => item.OrderItemId).HasColumnName("order_item_id");
        builder.Property(item => item.LineNumber).HasColumnName("line_number");
        builder.Property(item => item.IsTakeaway).HasColumnName("is_takeaway").HasDefaultValue(false);
        builder.Property(item => item.Barcode).HasColumnName("barcode").HasMaxLength(100);
        builder.Property(item => item.ItemName).HasColumnName("item_name").HasColumnType("varchar");
        builder.Property(item => item.UnitOfMeasureCode).HasColumnName("unit_of_measure_code").HasColumnType("varchar");
        builder.Property(item => item.Quantity).HasColumnName("quantity").HasPrecision(18, 4);
        builder.Property(item => item.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 4);
        builder.Property(item => item.LineSubtotal).HasColumnName("line_subtotal").HasPrecision(18, 2);
        builder.Property(item => item.LineTotal).HasColumnName("line_total").HasPrecision(18, 2);
        builder.Property(item => item.ComboComponentsSnapshot).HasColumnName("combo_components_snapshot").HasColumnType("jsonb");

        builder.HasOne<Sale>().WithMany(sale => sale.Items).HasForeignKey(item => new { item.SaleId, item.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sale_items_sale_id");
        builder.HasOne<Product>().WithMany().HasForeignKey(item => new { item.ProductId, item.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sale_items_product_id");
        builder.HasOne<OrderItem>().WithMany().HasForeignKey(item => new { item.OrderItemId, item.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sale_items_order_item_id");
    }
}
