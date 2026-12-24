using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Orders;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    internal const string LineNumberIndexName = "IX_order_items_business_id_order_id_line_number";

    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(item => item.Id);
        builder.HasAlternateKey(item => new { item.Id, item.BusinessId });
        builder.HasIndex(item => new { item.BusinessId, item.OrderId, item.LineNumber }).IsUnique().HasDatabaseName(LineNumberIndexName);

        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.BusinessId).HasColumnName("business_id");
        builder.Property(item => item.OrderId).HasColumnName("order_id");
        builder.Property(item => item.ProductId).HasColumnName("product_id");
        builder.Property(item => item.CategoryId).HasColumnName("category_id");
        builder.Property(item => item.CategoryName).HasColumnName("category_name").HasColumnType("varchar");
        builder.Property(item => item.IsTakeaway).HasColumnName("is_takeaway").HasDefaultValue(false);
        builder.Property(item => item.UserId).HasColumnName("user_id");
        builder.Property(item => item.AddedByName).HasColumnName("added_by_name").HasColumnType("varchar");
        builder.Property(item => item.AddedByRoleName).HasColumnName("added_by_role_name").HasColumnType("varchar");
        builder.Property(item => item.AddedAt).HasColumnName("added_at");
        builder.Property(item => item.LineNumber).HasColumnName("line_number");
        builder.Property(item => item.Barcode).HasColumnName("barcode").HasMaxLength(100);
        builder.Property(item => item.ItemName).HasColumnName("item_name").HasColumnType("varchar");
        builder.Property(item => item.UnitOfMeasureCode).HasColumnName("unit_of_measure_code").HasColumnType("varchar");
        builder.Property(item => item.Quantity).HasColumnName("quantity").HasPrecision(18, 4);
        builder.Property(item => item.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 4);
        builder.Property(item => item.LineSubtotal).HasColumnName("line_subtotal").HasPrecision(18, 2);
        builder.Property(item => item.LineTotal).HasColumnName("line_total").HasPrecision(18, 2);
        builder.Property(item => item.Notes).HasColumnName("notes").HasColumnType("varchar");
        builder.Property(item => item.ComboComponentsSnapshot).HasColumnName("combo_components_snapshot").HasColumnType("jsonb");
        builder.Property(item => item.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(item => item.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Order>().WithMany(order => order.Items).HasForeignKey(item => new { item.OrderId, item.BusinessId })
            .HasPrincipalKey(order => new { order.Id, order.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_order_items_order_id");
        builder.HasOne<Product>().WithMany().HasForeignKey(item => new { item.ProductId, item.BusinessId })
            .HasPrincipalKey(product => new { product.Id, product.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_order_items_product_id");
        builder.HasOne<User>().WithMany().HasForeignKey(item => new { item.UserId, item.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_order_items_user_id");
    }
}
