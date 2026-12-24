using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Sales;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    internal const string OrderIndexName = "ux_sales_business_order";

    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable("sales");
        builder.HasKey(sale => sale.Id);
        builder.HasAlternateKey(sale => new { sale.Id, sale.BusinessId });
        builder.HasIndex(sale => new { sale.BusinessId, sale.Series, sale.Number }).IsUnique();
        builder.HasIndex(sale => new { sale.BusinessId, sale.OrderId }).IsUnique().HasDatabaseName(OrderIndexName);
        builder.HasIndex(sale => new { sale.BusinessId, sale.CashRegisterSessionId });

        builder.Property(sale => sale.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(sale => sale.BusinessId).HasColumnName("business_id");
        builder.Property(sale => sale.BranchId).HasColumnName("branch_id");
        builder.Property(sale => sale.OrderId).HasColumnName("order_id");
        builder.Property(sale => sale.CashRegisterSessionId).HasColumnName("cash_register_session_id");
        builder.Property(sale => sale.UserId).HasColumnName("user_id");
        builder.Property(sale => sale.Type).HasColumnName("type").HasColumnType("varchar");
        builder.Property(sale => sale.Series).HasColumnName("series").HasColumnType("varchar");
        builder.Property(sale => sale.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(sale => sale.PaymentTerms).HasColumnName("payment_terms").HasColumnType("varchar");
        builder.Property(sale => sale.Number).HasColumnName("number").UseIdentityByDefaultColumn();
        builder.Property(sale => sale.CurrencyCode).HasColumnName("currency_code").HasColumnType("char(3)");
        builder.Property(sale => sale.Subtotal).HasColumnName("subtotal").HasPrecision(18, 2);
        builder.Property(sale => sale.Total).HasColumnName("total").HasPrecision(18, 2);
        builder.Property(sale => sale.TotalCharges).HasColumnName("total_charges").HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(sale => sale.ChargesSnapshot).HasColumnName("charges_snapshot").HasColumnType("jsonb");
        builder.Property(sale => sale.OperationAt).HasColumnName("operation_at");
        builder.Property(sale => sale.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(sale => sale.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(sale => sale.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Branch>().WithMany().HasForeignKey(sale => new { sale.BranchId, sale.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sales_branch_id");
        builder.HasOne<Order>().WithMany().HasForeignKey(sale => new { sale.OrderId, sale.BusinessId, sale.BranchId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId, parent.BranchId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sales_order_id");
        builder.HasOne<CashRegisterSession>().WithMany().HasForeignKey(sale => new { sale.CashRegisterSessionId, sale.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sales_cash_register_session_id");
        builder.HasOne<User>().WithMany().HasForeignKey(sale => new { sale.UserId, sale.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_sales_user_id");
    }
}
