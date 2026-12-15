using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Typologies;
using MiPos.Infrastructure.Persistence.Configurations;
using Npgsql;

namespace MiPos.Infrastructure.Persistence;

public class MiPosDbContext(DbContextOptions<MiPosDbContext> options)
    : DbContext(options), IMiPosDbContext
{
    public DbSet<Typology> Typologies => Set<Typology>();
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ComboComponent> ComboComponents => Set<ComboComponent>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken) =>
        Database.BeginTransactionAsync(isolationLevel, cancellationToken);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // The DBML defines indexes explicitly.
        configurationBuilder.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MiPosDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } error)
        {
            switch (error.ConstraintName)
            {
                case UserConfiguration.UsernameIndexName:
                    throw new ConflictException("Usuario duplicado", "Ese nombre de usuario ya está en uso.");
                case CategoryConfiguration.BusinessCodeIndexName:
                    throw new ConflictException("Categoría duplicada", "Ese código de categoría ya está en uso.");
                case ProductConfiguration.BusinessBarcodeIndexName:
                    throw new ConflictException("Código de barras duplicado", "Ese código de barras ya está en uso.");
                default:
                    throw;
            }
        }
    }
}
