using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.RestaurantTables;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class RestaurantTableConfiguration : IEntityTypeConfiguration<RestaurantTable>
{
    internal const string BranchCodeIndexName = "IX_restaurant_tables_business_id_branch_id_code";

    public void Configure(EntityTypeBuilder<RestaurantTable> builder)
    {
        builder.ToTable("restaurant_tables");
        builder.HasKey(table => table.Id);
        builder.HasIndex(table => new { table.Id, table.BusinessId }).IsUnique();
        builder.HasAlternateKey(table => new { table.Id, table.BusinessId, table.BranchId });
        builder.HasIndex(table => new { table.BusinessId, table.BranchId, table.Code }).IsUnique().HasDatabaseName(BranchCodeIndexName);

        builder.Property(table => table.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(table => table.BusinessId).HasColumnName("business_id");
        builder.Property(table => table.BranchId).HasColumnName("branch_id");
        builder.Property(table => table.Code).HasColumnName("code").HasColumnType("varchar");
        builder.Property(table => table.Name).HasColumnName("name").HasColumnType("varchar");
        builder.Property(table => table.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(table => table.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(table => table.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(table => table.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(table => table.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasOne<Business>().WithMany().HasForeignKey(table => table.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_restaurant_tables_business_id");
        builder.HasOne<Branch>().WithMany().HasForeignKey(table => new { table.BranchId, table.BusinessId })
            .HasPrincipalKey(branch => new { branch.Id, branch.BusinessId })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_restaurant_tables_branch_id");
    }
}
