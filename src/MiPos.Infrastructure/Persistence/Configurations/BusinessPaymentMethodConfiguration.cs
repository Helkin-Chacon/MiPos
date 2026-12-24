using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Payments;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class BusinessPaymentMethodConfiguration : IEntityTypeConfiguration<BusinessPaymentMethod>
{
    public void Configure(EntityTypeBuilder<BusinessPaymentMethod> builder)
    {
        builder.ToTable("business_payment_methods");
        builder.HasKey(method => method.Id);
        builder.HasAlternateKey(method => new { method.Id, method.BusinessId });
        builder.HasIndex(method => new { method.BusinessId, method.PaymentMethodId }).IsUnique();

        builder.Property(method => method.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(method => method.BusinessId).HasColumnName("business_id");
        builder.Property(method => method.PaymentMethodId).HasColumnName("payment_method_id");
        builder.Property(method => method.IsActive).HasColumnName("is_active");
        builder.Property(method => method.DeletedAt).HasColumnName("deleted_at");
        builder.Property(method => method.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(method => method.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(method => method.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Business>().WithMany().HasForeignKey(method => method.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_business_payment_methods_business_id");
        builder.HasOne<PaymentMethod>().WithMany().HasForeignKey(method => method.PaymentMethodId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_business_payment_methods_payment_method_id");
    }
}
