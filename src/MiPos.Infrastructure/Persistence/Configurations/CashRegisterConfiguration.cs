using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class CashRegisterConfiguration : IEntityTypeConfiguration<CashRegister>
{
    internal const string BranchCodeIndexName = "ux_cash_registers_business_branch_code";

    public void Configure(EntityTypeBuilder<CashRegister> builder)
    {
        builder.ToTable("cash_registers");
        builder.HasKey(register => register.Id);
        builder.HasAlternateKey(register => new { register.Id, register.BusinessId });
        builder.HasIndex(register => new { register.BusinessId, register.BranchId, register.Code })
            .IsUnique().HasDatabaseName(BranchCodeIndexName);

        builder.Property(register => register.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(register => register.BusinessId).HasColumnName("business_id");
        builder.Property(register => register.BranchId).HasColumnName("branch_id");
        builder.Property(register => register.Code).HasColumnName("code").HasColumnType("varchar");
        builder.Property(register => register.Name).HasColumnName("name").HasColumnType("varchar");
        builder.Property(register => register.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(register => register.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(register => register.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(register => register.DeletedAt).HasColumnName("deleted_at");
        builder.Property(register => register.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasOne<Business>().WithMany().HasForeignKey(register => register.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_registers_business_id");
        builder.HasOne<Branch>().WithMany().HasForeignKey(register => new { register.BranchId, register.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_registers_branch_id");
    }
}
