using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches", table =>
            table.HasCheckConstraint("ck_branches_packaging_charge_mode",
                "packaging_charge_mode IN ('PER_ORDER', 'PER_TAKEAWAY_UNIT')"));
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(entity => entity.BusinessId).HasColumnName("business_id");
        builder.Property(entity => entity.Name).HasColumnName("name").HasColumnType("varchar").IsRequired();
        builder.Property(entity => entity.DepartmentId).HasColumnName("department_id");
        builder.Property(entity => entity.MunicipalityId).HasColumnName("municipality_id");
        builder.Property(entity => entity.Address).HasColumnName("address").HasColumnType("varchar");
        builder.Property(entity => entity.Phone).HasColumnName("phone").HasColumnType("varchar");
        builder.Property(entity => entity.OperationModeId).HasColumnName("operation_mode_id");
        builder.Property(entity => entity.UsesTables).HasColumnName("uses_tables").HasDefaultValue(false);
        builder.Property(entity => entity.DineInEnabled).HasColumnName("dine_in_enabled").HasDefaultValue(true);
        builder.Property(entity => entity.TakeawayEnabled).HasColumnName("takeaway_enabled").HasDefaultValue(true);
        builder.Property(entity => entity.DeliveryEnabled).HasColumnName("delivery_enabled").HasDefaultValue(true);
        builder.Property(entity => entity.PackagingChargeEnabled).HasColumnName("packaging_charge_enabled").HasDefaultValue(false);
        builder.Property(entity => entity.PackagingChargeAmount).HasColumnName("packaging_charge_amount").HasPrecision(18, 2);
        builder.Property(entity => entity.PackagingChargeMode).HasColumnName("packaging_charge_mode")
            .HasColumnType("varchar").HasDefaultValue(Branch.DefaultPackagingChargeMode);
        builder.Property(entity => entity.DefaultDeliveryFee).HasColumnName("default_delivery_fee").HasPrecision(18, 2);
        builder.Property(entity => entity.AllowDeliveryFeeOverride).HasColumnName("allow_delivery_fee_override").HasDefaultValue(true);
        builder.Property(entity => entity.InventoryEnabled).HasColumnName("inventory_enabled").HasDefaultValue(false);
        builder.Property(entity => entity.TimeZone).HasColumnName("time_zone").HasColumnType("varchar");
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(entity => entity.DeletedAt).HasColumnName("deleted_at");
        builder.Property(entity => entity.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasIndex(entity => new { entity.Id, entity.BusinessId }).IsUnique();
        builder.HasOne(entity => entity.Business).WithMany().HasForeignKey(entity => entity.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_branches_business_id");
        builder.HasIndex(entity => entity.DepartmentId);
        builder.HasIndex(entity => entity.MunicipalityId);
        builder.HasOne<Typology>().WithMany().HasForeignKey(entity => entity.DepartmentId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_branches_department_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(entity => entity.MunicipalityId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_branches_municipality_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(entity => entity.OperationModeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_branches_operation_mode_id");
    }
}
