using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class CashRegisterMovementConfiguration : IEntityTypeConfiguration<CashRegisterMovement>
{
    public void Configure(EntityTypeBuilder<CashRegisterMovement> builder)
    {
        builder.ToTable("cash_register_movements", table =>
            table.HasCheckConstraint("ck_cash_register_movements_amount", "amount > 0"));
        builder.HasKey(movement => movement.Id);
        builder.HasAlternateKey(movement => new { movement.Id, movement.BusinessId });
        builder.HasIndex(movement => new { movement.BusinessId, movement.CashRegisterSessionId, movement.OperationAt });

        builder.Property(movement => movement.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(movement => movement.BusinessId).HasColumnName("business_id");
        builder.Property(movement => movement.CashRegisterSessionId).HasColumnName("cash_register_session_id");
        builder.Property(movement => movement.UserId).HasColumnName("user_id");
        builder.Property(movement => movement.MovementTypeId).HasColumnName("movement_type_id");
        builder.Property(movement => movement.Amount).HasColumnName("amount").HasPrecision(18, 2);
        builder.Property(movement => movement.Reason).HasColumnName("reason").HasColumnType("varchar");
        builder.Property(movement => movement.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(movement => movement.OperationAt).HasColumnName("operation_at");
        builder.Property(movement => movement.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(movement => movement.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(movement => movement.Version).HasColumnName("version").HasDefaultValue(1L);

        builder.HasOne<Business>().WithMany().HasForeignKey(movement => movement.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_movements_business_id");
        builder.HasOne<CashRegisterSession>().WithMany()
            .HasForeignKey(movement => new { movement.CashRegisterSessionId, movement.BusinessId })
            .HasPrincipalKey(session => new { session.Id, session.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_movements_cash_register_session_id");
        builder.HasOne<User>().WithMany().HasForeignKey(movement => new { movement.UserId, movement.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_movements_user_id");
        builder.HasOne<Typology>().WithMany().HasForeignKey(movement => movement.MovementTypeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_movements_movement_type_id");
    }
}
