using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Payments;
using MiPos.Domain.Entities.Sales;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(payment => payment.Id);
        builder.HasAlternateKey(payment => new { payment.Id, payment.BusinessId });
        builder.HasIndex(payment => new { payment.BusinessId, payment.CashRegisterSessionId });

        builder.Property(payment => payment.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(payment => payment.BusinessId).HasColumnName("business_id");
        builder.Property(payment => payment.SaleId).HasColumnName("sale_id");
        builder.Property(payment => payment.BusinessPaymentMethodId).HasColumnName("business_payment_method_id");
        builder.Property(payment => payment.UserId).HasColumnName("user_id");
        builder.Property(payment => payment.CashRegisterSessionId).HasColumnName("cash_register_session_id");
        builder.Property(payment => payment.Type).HasColumnName("type").HasColumnType("varchar");
        builder.Property(payment => payment.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(payment => payment.PaymentMethodCodeSnapshot).HasColumnName("payment_method_code_snapshot").HasColumnType("varchar");
        builder.Property(payment => payment.PaymentMethodNameSnapshot).HasColumnName("payment_method_name_snapshot").HasColumnType("varchar");
        builder.Property(payment => payment.AffectsCashRegisterSnapshot).HasColumnName("affects_cash_register_snapshot");
        builder.Property(payment => payment.CurrencyCode).HasColumnName("currency_code").HasColumnType("char(3)");
        builder.Property(payment => payment.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(payment => payment.AmountTendered).HasColumnName("amount_tendered").HasPrecision(18, 2);
        builder.Property(payment => payment.ChangeGiven).HasColumnName("change_given").HasPrecision(18, 2);
        builder.Property(payment => payment.OperationAt).HasColumnName("operation_at");
        builder.Property(payment => payment.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(payment => payment.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(payment => payment.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Sale>().WithMany().HasForeignKey(payment => new { payment.SaleId, payment.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_payments_sale_id");
        builder.HasOne<BusinessPaymentMethod>().WithMany().HasForeignKey(payment => new { payment.BusinessPaymentMethodId, payment.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_payments_business_payment_method_id");
        builder.HasOne<User>().WithMany().HasForeignKey(payment => new { payment.UserId, payment.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_payments_user_id");
        builder.HasOne<CashRegisterSession>().WithMany().HasForeignKey(payment => new { payment.CashRegisterSessionId, payment.BusinessId })
            .HasPrincipalKey(parent => new { parent.Id, parent.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_payments_cash_register_session_id");
    }
}
