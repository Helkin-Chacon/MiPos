using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Inventory;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.Payments;
using MiPos.Domain.Entities.RestaurantTables;
using MiPos.Domain.Entities.Sales;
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
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<BusinessPaymentMethod> BusinessPaymentMethods => Set<BusinessPaymentMethod>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<CashRegister> CashRegisters => Set<CashRegister>();
    public DbSet<CashRegisterSession> CashRegisterSessions => Set<CashRegisterSession>();
    public DbSet<CashRegisterMovement> CashRegisterMovements => Set<CashRegisterMovement>();
    public DbSet<RestaurantTable> RestaurantTables => Set<RestaurantTable>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBranchPrice> ProductBranchPrices => Set<ProductBranchPrice>();
    public DbSet<ComboComponent> ComboComponents => Set<ComboComponent>();
    public DbSet<ProductInventory> ProductInventories => Set<ProductInventory>();
    public DbSet<InventoryMovement> InventoryMovements => Set<InventoryMovement>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public Task<CashRegisterSession?> FindCashRegisterSessionForUpdateAsync(Guid businessId, Guid branchId,
        Guid sessionId, CancellationToken cancellationToken) =>
        CashRegisterSessions.FromSql($"""
        SELECT session.*
        FROM cash_register_sessions AS session
        JOIN cash_registers AS register
            ON register.id = session.cash_register_id AND register.business_id = session.business_id
        WHERE session.id = {sessionId} AND session.business_id = {businessId} AND register.branch_id = {branchId}
        FOR NO KEY UPDATE OF session
        """).SingleOrDefaultAsync(cancellationToken);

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
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: InventoryMovementConfiguration.UserConstraintName })
        {
            throw new BusinessValidationException("Usuario de inventario inválido",
                "El usuario del movimiento debe pertenecer al negocio indicado.");
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } error)
        {
            switch (error.ConstraintName)
            {
                case CashRegisterConfiguration.BranchCodeIndexName:
                    throw new ConflictException("Caja actualizada", "Consulta el turno actual de la caja antes de volver a abrirla.");
                case CashRegisterSessionConfiguration.OpenRegisterIndexName:
                    throw new ConflictException("Caja ya abierta", "La caja principal ya tiene un turno abierto.");
                case OrderItemConfiguration.LineNumberIndexName:
                    throw new ConflictException("Pedido actualizado", "Consulta la versión actual del pedido antes de modificarlo.");
                case SaleConfiguration.OrderIndexName:
                    throw new ConflictException("Pedido cobrado", "Este pedido ya tiene una venta registrada.");
                case OrderConfiguration.OpenTableIndexName:
                    throw new ConflictException("Mesa ocupada", "La mesa ya tiene un pedido abierto.");
                case RestaurantTableConfiguration.BranchCodeIndexName:
                    throw new ConflictException("Código de mesa duplicado", "Ese código de mesa ya está en uso en la sede.");
                case UserConfiguration.UsernameIndexName:
                    throw new ConflictException("Usuario duplicado", "Ese nombre de usuario ya está en uso.");
                case CategoryConfiguration.BusinessCodeIndexName:
                    throw new ConflictException("Categoría duplicada", "Ese código de categoría ya está en uso.");
                case ProductInventoryConfiguration.BusinessProductIndexName:
                case ProductInventoryConfiguration.BusinessBranchProductIndexName:
                    throw new ConflictException("Inventario actualizado", "Vuelve a cargar el inventario antes de guardar.");
                case ProductConfiguration.BusinessBarcodeIndexName:
                    throw new ConflictException("Código de barras duplicado", "Ese código de barras ya está en uso.");
                default:
                    throw;
            }
        }
    }
}
