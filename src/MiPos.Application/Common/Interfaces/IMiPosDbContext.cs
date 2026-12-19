using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MiPos.Domain.Entities.CashRegisters;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Identity;
using MiPos.Domain.Entities.Inventory;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Entities.RestaurantTables;
using MiPos.Domain.Entities.Typologies;

namespace MiPos.Application.Common.Interfaces;

public interface IMiPosDbContext
{
    DbSet<Typology> Typologies { get; }
    DbSet<Business> Businesses { get; }
    DbSet<Branch> Branches { get; }
    DbSet<Order> Orders { get; }
    DbSet<CashRegister> CashRegisters { get; }
    DbSet<CashRegisterSession> CashRegisterSessions { get; }
    DbSet<CashRegisterMovement> CashRegisterMovements { get; }
    DbSet<RestaurantTable> RestaurantTables { get; }
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductBranchPrice> ProductBranchPrices { get; }
    DbSet<ComboComponent> ComboComponents { get; }
    DbSet<ProductInventory> ProductInventories { get; }
    DbSet<InventoryMovement> InventoryMovements { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<RolePermission> RolePermissions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken);
}
