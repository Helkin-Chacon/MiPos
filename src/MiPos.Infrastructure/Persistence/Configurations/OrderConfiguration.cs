using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.RestaurantTables;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    internal const string OpenTableIndexName = "ux_orders_open_table";

    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(order => order.Id);
        builder.HasAlternateKey(order => new { order.Id, order.BusinessId });
        builder.HasAlternateKey(order => new { order.Id, order.BusinessId, order.BranchId });
        builder.HasIndex(order => new { order.BusinessId, order.BranchId, order.Number }).IsUnique();
        builder.HasIndex(order => new { order.BusinessId, order.BranchId, order.RestaurantTableId }).IsUnique()
            .HasFilter("status = 'OPEN' AND restaurant_table_id IS NOT NULL").HasDatabaseName(OpenTableIndexName);

        builder.Property(order => order.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(order => order.BusinessId).HasColumnName("business_id");
        builder.Property(order => order.BranchId).HasColumnName("branch_id");
        builder.Property(order => order.RestaurantTableId).HasColumnName("restaurant_table_id");
        builder.Property(order => order.OrderTypeId).HasColumnName("order_type_id");
        builder.Property(order => order.OpenedByUserId).HasColumnName("opened_by_user_id");
        builder.Property(order => order.ClosedByUserId).HasColumnName("closed_by_user_id");
        builder.Property(order => order.Number).HasColumnName("number").UseIdentityByDefaultColumn();
        builder.Property(order => order.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(order => order.CurrencyCode).HasColumnName("currency_code").HasColumnType("char(3)");
        builder.Property(order => order.OpenedAt).HasColumnName("opened_at");
        builder.Property(order => order.ClosedAt).HasColumnName("closed_at");
        builder.Property(order => order.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(order => order.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(order => order.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasOne<Branch>().WithMany().HasForeignKey(order => new { order.BranchId, order.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_orders_branch_id");
        builder.HasOne<RestaurantTable>().WithMany()
            .HasForeignKey(order => new { order.RestaurantTableId, order.BusinessId, order.BranchId })
            .HasPrincipalKey(table => new { table.Id, table.BusinessId, table.BranchId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_orders_restaurant_table_id");
        builder.HasOne<User>().WithMany().HasForeignKey(order => new { order.OpenedByUserId, order.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_orders_opened_by_user_id");
        builder.HasOne<User>().WithMany().HasForeignKey(order => new { order.ClosedByUserId, order.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_orders_closed_by_user_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(order => order.OrderTypeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_orders_order_type_id");
    }
}
