using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Inventory;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class InventoryMovementConfiguration : IEntityTypeConfiguration<InventoryMovement>
{
    internal const string UserConstraintName = "fk_inventory_movements_user_id";

    public void Configure(EntityTypeBuilder<InventoryMovement> builder)
    {
        builder.ToTable("inventory_movements");
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => new { item.Id, item.BusinessId }).IsUnique();
        builder.HasIndex(item => new { item.BusinessId, item.ProductInventoryId, item.OperationAt });

        builder.Property(item => item.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(item => item.BusinessId).HasColumnName("business_id");
        builder.Property(item => item.ProductInventoryId).HasColumnName("product_inventory_id");
        builder.Property(item => item.BranchId).HasColumnName("branch_id");
        builder.Property(item => item.UserId).HasColumnName("user_id");
        builder.Property(item => item.MovementTypeId).HasColumnName("movement_type_id");
        builder.Property(item => item.QuantityDelta).HasColumnName("quantity_delta").HasPrecision(18, 4);
        builder.Property(item => item.PreviousQuantity).HasColumnName("previous_quantity").HasPrecision(18, 4);
        builder.Property(item => item.ResultingQuantity).HasColumnName("resulting_quantity").HasPrecision(18, 4);
        builder.Property(item => item.OperationAt).HasColumnName("operation_at");
        builder.Property(item => item.Reason).HasColumnName("reason").HasColumnType("varchar");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(item => item.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Business>().WithMany().HasForeignKey(item => item.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_inventory_movements_business_id");
        builder.HasOne<ProductInventory>().WithMany().HasForeignKey(item => new { item.ProductInventoryId, item.BusinessId })
            .HasPrincipalKey(inventory => new { inventory.Id, inventory.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_inventory_movements_product_inventory_id");
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => new { item.BranchId, item.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_inventory_movements_branch_id");
        builder.HasOne<User>().WithMany().HasForeignKey(item => new { item.UserId, item.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName(UserConstraintName);
        builder.HasOne<Typology>().WithMany().HasForeignKey(item => item.MovementTypeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_inventory_movements_movement_type_id");
    }
}
