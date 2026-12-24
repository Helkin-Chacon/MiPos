using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class CashRegisterSessionConfiguration : IEntityTypeConfiguration<CashRegisterSession>
{
    internal const string OpenRegisterIndexName = "ux_cash_register_sessions_open_register";

    public void Configure(EntityTypeBuilder<CashRegisterSession> builder)
    {
        builder.ToTable("cash_register_sessions", table =>
        {
            table.HasCheckConstraint("ck_cash_register_sessions_opening_amount", "opening_amount >= 0");
            table.HasCheckConstraint("ck_cash_register_sessions_status", "status IN ('OPEN', 'CLOSED')");
        });
        builder.HasKey(session => session.Id);
        builder.HasAlternateKey(session => new { session.Id, session.BusinessId });
        builder.HasIndex(session => session.CashRegisterId).IsUnique()
            .HasFilter("status = 'OPEN'").HasDatabaseName(OpenRegisterIndexName);

        builder.Property(session => session.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(session => session.BusinessId).HasColumnName("business_id");
        builder.Property(session => session.CashRegisterId).HasColumnName("cash_register_id");
        builder.Property(session => session.OpenedByUserId).HasColumnName("opened_by_user_id");
        builder.Property(session => session.ResponsibleUserId).HasColumnName("responsible_user_id");
        builder.Property(session => session.Status).HasColumnName("status").HasColumnType("varchar");
        builder.Property(session => session.OpeningAmount).HasColumnName("opening_amount").HasPrecision(18, 2);
        builder.Property(session => session.OpenedAt).HasColumnName("opened_at");
        builder.Property(session => session.ClosedByUserId).HasColumnName("closed_by_user_id");
        builder.Property(session => session.ClosedAt).HasColumnName("closed_at");
        builder.Property(session => session.CountedCash).HasColumnName("declared_closing_amount").HasPrecision(18, 2);
        builder.Property(session => session.ExpectedClosingAmount).HasColumnName("expected_closing_amount").HasPrecision(18, 2);
        builder.Property(session => session.ClosingDifference).HasColumnName("closing_difference").HasPrecision(18, 2);
        builder.Property(session => session.ClosingReasonId).HasColumnName("closing_reason_id");
        builder.Property(session => session.Notes).HasColumnName("notes").HasColumnType("varchar");
        builder.Property(session => session.ClosingSummarySnapshot).HasColumnName("closing_summary_snapshot").HasColumnType("jsonb");
        builder.Property(session => session.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(session => session.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(session => session.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasOne<Typology>().WithMany().HasForeignKey(session => session.ClosingReasonId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_closing_reason_id");
        builder.HasOne<Business>().WithMany().HasForeignKey(session => session.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_business_id");
        builder.HasOne<CashRegister>().WithMany().HasForeignKey(session => new { session.CashRegisterId, session.BusinessId })
            .HasPrincipalKey(register => new { register.Id, register.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_cash_register_id");
        builder.HasOne<User>().WithMany().HasForeignKey(session => new { session.OpenedByUserId, session.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_opened_by_user_id");
        builder.HasOne<User>().WithMany().HasForeignKey(session => new { session.ClosedByUserId, session.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_closed_by_user_id");
        builder.HasOne<User>().WithMany().HasForeignKey(session => new { session.ResponsibleUserId, session.BusinessId })
            .HasPrincipalKey(user => new { user.Id, user.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_cash_register_sessions_responsible_user_id");
    }
}
