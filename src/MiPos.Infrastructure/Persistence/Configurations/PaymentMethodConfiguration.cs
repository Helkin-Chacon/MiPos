using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Payments;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods");
        builder.HasKey(method => method.Id);
        builder.HasIndex(method => method.Code).IsUnique();

        builder.Property(method => method.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(method => method.Code).HasColumnName("code").HasColumnType("varchar");
        builder.Property(method => method.Name).HasColumnName("name").HasColumnType("varchar");
        builder.Property(method => method.AffectsCashRegister).HasColumnName("affects_cash_register");
        builder.Property(method => method.RequiresReference).HasColumnName("requires_reference");
        builder.Property(method => method.IsActive).HasColumnName("is_active");

        builder.HasData(new PaymentMethod
        {
            Id = PaymentMethod.CashId,
            Code = PaymentMethod.CashCode,
            Name = "Efectivo",
            AffectsCashRegister = true
        }, new PaymentMethod
        {
            Id = PaymentMethod.BankTransferId,
            Code = PaymentMethod.BankTransferCode,
            Name = "Transferencia bancaria"
        });
    }
}
