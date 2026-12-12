using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Organization;

namespace MiPos.Infrastructure.Persistence.Configurations;

internal class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    internal const string BusinessCodeIndexName = "ux_categories_business_id_code";

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");
        builder.HasKey(entity => entity.Id);

        builder.Property(entity => entity.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(entity => entity.BusinessId).HasColumnName("business_id");
        builder.Property(entity => entity.Code).HasColumnName("code").HasColumnType("varchar").IsRequired();
        builder.Property(entity => entity.Name).HasColumnName("name").HasColumnType("varchar").IsRequired();
        builder.Property(entity => entity.Description).HasColumnName("description").HasColumnType("varchar");
        builder.Property(entity => entity.ImagePath).HasColumnName("image_path").HasColumnType("varchar");
        builder.Property(entity => entity.SortOrder).HasColumnName("sort_order").HasDefaultValue(0);
        builder.Property(entity => entity.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(entity => entity.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(entity => entity.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.Property(entity => entity.Version).HasColumnName("version").HasDefaultValue(1L).IsConcurrencyToken();

        builder.HasIndex(entity => new { entity.Id, entity.BusinessId }).IsUnique();
        builder.HasIndex(entity => new { entity.BusinessId, entity.Code }).IsUnique()
            .HasDatabaseName(BusinessCodeIndexName);
        builder.HasOne<Business>().WithMany().HasForeignKey(entity => entity.BusinessId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_categories_business_id");
    }
}
