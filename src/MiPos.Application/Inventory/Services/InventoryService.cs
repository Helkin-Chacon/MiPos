using Microsoft.EntityFrameworkCore;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Common.Responses;
using MiPos.Application.Inventory.Interfaces;
using MiPos.Application.Inventory.Requests;
using MiPos.Application.Inventory.Responses;
using MiPos.Application.Organization.Interfaces;
using MiPos.Domain.Constants.Catalog;
using MiPos.Domain.Entities.Catalog;
using MiPos.Domain.Entities.Inventory;
using MiPos.Domain.Enums.Organization;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Inventory.Services;

public class InventoryService(IMiPosDbContext dbContext, IBranchService branches, IRequestContext requestContext)
    : IInventoryService
{
    private const decimal MaximumQuantity = 99999999999999.9999m;

    public async Task UpdateProductInventoryAsync(Product product, Guid? branchId, bool? tracksInventory,
        decimal? quantity, CancellationToken cancellationToken)
    {
        if (tracksInventory is null && quantity is null)
        {
            return;
        }

        if (branchId is not Guid selectedBranch)
        {
            throw new BusinessValidationException("Sede requerida", "Selecciona una sede para guardar su inventario.");
        }

        await branches.FindBranchAsync(product.BusinessId, selectedBranch, cancellationToken);
        var balanceBranchId = await GetBalanceBranchIdAsync(product.BusinessId, selectedBranch, cancellationToken);
        var inventory = await Balances(product.BusinessId, balanceBranchId)
            .SingleOrDefaultAsync(item => item.ProductId == product.Id, cancellationToken);

        var trackingEnabled = tracksInventory ?? inventory?.TracksInventory ?? false;
        if (quantity is decimal requestedQuantity)
        {
            if (!trackingEnabled)
            {
                throw new BusinessValidationException("Inventario desactivado", "Activa el control de inventario para ajustar la cantidad.");
            }

            ValidateQuantity(requestedQuantity);
        }

        if (inventory is null && !trackingEnabled)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var movementType = InventoryMovementType.Adjustment;
        if (inventory is null)
        {
            if (quantity is null)
            {
                throw new BusinessValidationException("Cantidad inicial requerida", "Ingresa la cantidad inicial del inventario.");
            }

            inventory = new ProductInventory
            {
                Id = Guid.NewGuid(),
                BusinessId = product.BusinessId,
                ProductId = product.Id,
                BranchId = balanceBranchId,
                TracksInventory = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.ProductInventories.Add(inventory);
            movementType = InventoryMovementType.Inbound;
        }
        else
        {
            if (inventory.TracksInventory == trackingEnabled &&
                (quantity is null || quantity == inventory.CurrentQuantity))
            {
                return;
            }

            inventory.TracksInventory = trackingEnabled;
            inventory.UpdatedAt = now;
            inventory.Version++;
        }

        if (quantity is decimal resultingQuantity && resultingQuantity != inventory.CurrentQuantity)
        {
            var reason = movementType == InventoryMovementType.Inbound ? "Cantidad inicial" : "Edición del producto";
            AddMovement(inventory, selectedBranch, movementType, resultingQuantity, reason, now);
        }
    }

    public async Task<PagedResponse<InventoryProductResponse>> GetInventoryAsync(Guid businessId, Guid branchId,
        InventoryPageRequest request, CancellationToken cancellationToken)
    {
        await branches.FindBranchAsync(businessId, branchId, cancellationToken);

        var balanceBranchId = await GetBalanceBranchIdAsync(businessId, branchId, cancellationToken);
        var products = from product in InventoryProducts(businessId).AsNoTracking()
                       join inventory in Balances(businessId, balanceBranchId).AsNoTracking()
                           on product.Id equals inventory.ProductId into inventories
                       from balance in inventories.DefaultIfEmpty()
                       orderby product.Name, product.Id
                       select new InventoryProductResponse
                       {
                           ProductId = product.Id,
                           BranchId = branchId,
                           Name = product.Name,
                           UnitOfMeasureId = product.UnitOfMeasureId,
                           TracksInventory = balance != null && balance.TracksInventory,
                           CurrentQuantity = balance == null ? null : balance.CurrentQuantity
                       };
        return await ReadPageAsync(products, request, product => product, cancellationToken);
    }

    public async Task<PagedResponse<InventoryMovementResponse>> GetInventoryMovementsAsync(Guid businessId,
        Guid branchId, Guid productId, InventoryPageRequest request, CancellationToken cancellationToken)
    {
        await EnsureInventoryProductAsync(businessId, branchId, productId, cancellationToken);
        var balanceBranchId = await GetBalanceBranchIdAsync(businessId, branchId, cancellationToken);
        var movements = from movement in dbContext.InventoryMovements.AsNoTracking()
                        join inventory in Balances(businessId, balanceBranchId).AsNoTracking()
                            on movement.ProductInventoryId equals inventory.Id
                        where movement.BusinessId == businessId && inventory.ProductId == productId
                        orderby movement.OperationAt descending, movement.Id
                        select movement;
        return await ReadPageAsync(movements, request, ToMovementResponse, cancellationToken);
    }

    public async Task<InventoryMovementResponse> CreateInventoryMovementAsync(Guid businessId, Guid branchId,
        Guid productId, CreateInventoryMovementRequest request, CancellationToken cancellationToken)
    {
        await EnsureInventoryProductAsync(businessId, branchId, productId, cancellationToken);
        var balanceBranchId = await GetBalanceBranchIdAsync(businessId, branchId, cancellationToken);
        var inventory = await Balances(businessId, balanceBranchId)
            .SingleOrDefaultAsync(item => item.ProductId == productId && item.TracksInventory, cancellationToken)
            ?? throw new BusinessValidationException("Inventario desactivado",
                "Activa el control de inventario del producto en esta sede.");

        var movementType = (InventoryMovementType)request.MovementTypeId;
        ValidateQuantity(request.Quantity);
        var quantity = movementType switch
        {
            InventoryMovementType.Inbound => inventory.CurrentQuantity + request.Quantity,
            InventoryMovementType.Outbound => inventory.CurrentQuantity - request.Quantity,
            InventoryMovementType.Adjustment => request.Quantity,
            _ => throw new BusinessValidationException("Tipo de movimiento inválido", "Selecciona entrada, salida o ajuste.")
        };
        ValidateQuantity(quantity);

        if (quantity == inventory.CurrentQuantity)
        {
            throw new BusinessValidationException("Cantidad sin cambios", "El movimiento debe cambiar el saldo.");
        }

        var now = DateTime.UtcNow;
        inventory.UpdatedAt = now;
        inventory.Version++;
        var movement = AddMovement(inventory, branchId, movementType, quantity, request.Reason?.Trim(), now);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMovementResponse(movement);
    }

    private async Task<Guid?> GetBalanceBranchIdAsync(Guid businessId, Guid branchId, CancellationToken cancellationToken)
    {
        var mode = await dbContext.Businesses.Where(business => business.Id == businessId)
            .Select(business => business.InventoryMode).SingleAsync(cancellationToken);
        return mode == InventoryMode.Shared ? null : branchId;
    }

    private IQueryable<ProductInventory> Balances(Guid businessId, Guid? branchId) =>
        dbContext.ProductInventories.Where(item => item.BusinessId == businessId && item.BranchId == branchId);

    private IQueryable<Product> InventoryProducts(Guid businessId)
    {
        var comboCategories = dbContext.Categories.Where(category => category.BusinessId == businessId &&
            category.Code == CategoryCodes.Combos);
        return dbContext.Products.Where(product => product.BusinessId == businessId && product.DeletedAt == null &&
            !comboCategories.Any(category => category.Id == product.CategoryId));
    }

    private async Task EnsureInventoryProductAsync(Guid businessId, Guid branchId, Guid productId,
        CancellationToken cancellationToken)
    {
        await branches.FindBranchAsync(businessId, branchId, cancellationToken);
        if (!await InventoryProducts(businessId).AnyAsync(product => product.Id == productId, cancellationToken))
        {
            throw new NotFoundException("Producto no encontrado", "No existe un producto de inventario con ese identificador.");
        }
    }

    private InventoryMovement AddMovement(ProductInventory inventory, Guid branchId, InventoryMovementType type,
        decimal resultingQuantity, string? reason, DateTime now)
    {
        var movement = new InventoryMovement
        {
            Id = Guid.NewGuid(),
            BusinessId = inventory.BusinessId,
            ProductInventoryId = inventory.Id,
            BranchId = branchId,
            UserId = requestContext.UserId,
            MovementTypeId = (int)type,
            QuantityDelta = resultingQuantity - inventory.CurrentQuantity,
            PreviousQuantity = inventory.CurrentQuantity,
            ResultingQuantity = resultingQuantity,
            OperationAt = now,
            Reason = string.IsNullOrWhiteSpace(reason) ? null : reason,
            CreatedAt = now,
            UpdatedAt = now
        };
        inventory.CurrentQuantity = resultingQuantity;
        dbContext.InventoryMovements.Add(movement);
        return movement;
    }

    private static void ValidateQuantity(decimal quantity)
    {
        if (quantity < 0 || quantity > MaximumQuantity || decimal.Round(quantity, 4) != quantity)
        {
            throw new BusinessValidationException("Cantidad inválida",
                "La cantidad y el saldo resultante deben ser no negativos y admitir hasta cuatro decimales.");
        }
    }

    private static InventoryMovementResponse ToMovementResponse(InventoryMovement movement) => new()
    {
        Id = movement.Id,
        BranchId = movement.BranchId,
        UserId = movement.UserId,
        MovementTypeId = movement.MovementTypeId,
        QuantityDelta = movement.QuantityDelta,
        PreviousQuantity = movement.PreviousQuantity,
        ResultingQuantity = movement.ResultingQuantity,
        OperationAt = movement.OperationAt,
        Reason = movement.Reason
    };

    private static async Task<PagedResponse<TResponse>> ReadPageAsync<TSource, TResponse>(IQueryable<TSource> query,
        InventoryPageRequest request, Func<TSource, TResponse> map, CancellationToken cancellationToken)
    {
        var count = await query.CountAsync(cancellationToken);
        var offset = (long)(request.Page - 1) * request.PageSize;
        var items = offset < count ? await query.Skip((int)offset).Take(request.PageSize).ToListAsync(cancellationToken) : [];
        return new PagedResponse<TResponse>
        {
            Items = items.Select(map).ToList(),
            Page = request.Page,
            PageSize = request.PageSize,
            TotalCount = count,
            TotalPages = (int)Math.Ceiling((decimal)count / request.PageSize)
        };
    }
}
