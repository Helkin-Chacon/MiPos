using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MiPos.Application.Catalog.Interfaces;
using MiPos.Application.Catalog.Responses;
using MiPos.Application.Common.Exceptions;
using MiPos.Application.Common.Interfaces;
using MiPos.Application.Identity.Interfaces;
using MiPos.Application.Identity.Responses;
using MiPos.Application.Orders.Interfaces;
using MiPos.Application.Orders.Requests;
using MiPos.Application.Orders.Responses;
using MiPos.Application.Organization.Interfaces;
using MiPos.Domain.Entities.Orders;
using MiPos.Domain.Entities.Organization;
using MiPos.Domain.Enums.Typologies;

namespace MiPos.Application.Orders.Services;

public class OrderService(IMiPosDbContext dbContext, IProductService products, IProfileService profiles, IBranchService branches)
    : IOrderService
{
    private const decimal MaximumLineTotal = 9999999999999999.99m;
    private const int MaximumNotesLength = 500;

    public async Task<OrderResponse> CreateOrderAsync(Guid businessId, Guid branchId, CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var (branch, profile) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        if (!branch.UsesTables)
        {
            throw new BusinessValidationException("Manejo de mesas desactivado", "La sede no tiene habilitado el manejo de mesas.");
        }

        if (!await dbContext.RestaurantTables.AnyAsync(table => table.Id == request.TableId && table.BusinessId == businessId &&
            table.BranchId == branchId && table.IsActive, cancellationToken))
        {
            throw new NotFoundException("Mesa no encontrada", "No existe una mesa activa con ese identificador en la sede.");
        }

        if (await dbContext.Orders.AnyAsync(order => order.BusinessId == businessId && order.BranchId == branchId &&
            order.RestaurantTableId == request.TableId && order.Status == Order.OpenStatus, cancellationToken))
        {
            throw new ConflictException("Mesa ocupada", "La mesa ya tiene un pedido abierto.");
        }

        if (request.Items is not { Count: > 0 } || request.Items.Any(item =>
            item is null || item.ProductId == Guid.Empty || item.Quantity <= 0 || decimal.Round(item.Quantity, 4) != item.Quantity))
        {
            throw new BusinessValidationException("Pedido inválido", "Incluye productos y cantidades positivas con hasta cuatro decimales.");
        }

        if (request.Items.Any(item => item.Notes?.Trim().Length > MaximumNotesLength))
        {
            throw new BusinessValidationException("Indicaciones inválidas",
                $"Las indicaciones por producto no pueden superar {MaximumNotesLength} caracteres.");
        }

        var productIds = request.Items.Select(item => item.ProductId).Distinct().ToArray();
        var sellable = await products.GetSellableProductsByIdsAsync(businessId, branchId, productIds, cancellationToken);
        if (sellable.Count != productIds.Length)
        {
            throw new BusinessValidationException("Producto no disponible", "El pedido contiene artículos que no están disponibles para la venta en la sede.");
        }

        var productById = sellable.ToDictionary(product => product.Id);
        var unitIds = sellable.Select(product => product.UnitOfMeasureId).Distinct().ToArray();
        var unitCodes = await dbContext.Typologies.AsNoTracking()
            .Where(unit => unit.GroupId == (int)TypologyGroup.UnitOfMeasure && unitIds.Contains(unit.Id))
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Code, cancellationToken);
        var components = await (
            from component in dbContext.ComboComponents.AsNoTracking()
            join product in dbContext.Products.AsNoTracking()
                on new { Id = component.ProductId, component.BusinessId } equals new { product.Id, product.BusinessId }
            where component.BusinessId == businessId && productIds.Contains(component.ComboId)
            orderby component.SortOrder
            select new
            {
                component.ComboId,
                Item = new ComboComponentResponse { ProductId = product.Id, Name = product.Name, Quantity = component.Quantity }
            }).ToListAsync(cancellationToken);
        var snapshots = components.GroupBy(component => component.ComboId).ToDictionary(group => group.Key,
            group => JsonSerializer.Serialize(group.Select(component => component.Item), JsonSerializerOptions.Web));

        var now = DateTime.UtcNow;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            BranchId = branchId,
            RestaurantTableId = request.TableId,
            OrderTypeId = (int)OrderType.DineIn,
            OpenedByUserId = profile.Id,
            CurrencyCode = sellable[0].CurrencyCode,
            OpenedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var requestedItem in request.Items)
        {
            var product = productById[requestedItem.ProductId];
            var unitPrice = product.Price!.Value;
            var lineTotal = decimal.Round(unitPrice * requestedItem.Quantity, 2, MidpointRounding.AwayFromZero);
            if (lineTotal > MaximumLineTotal)
            {
                throw new BusinessValidationException("Importe inválido", "El total de una línea supera el valor permitido.");
            }

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                BusinessId = businessId,
                OrderId = order.Id,
                ProductId = product.Id,
                UserId = profile.Id,
                LineNumber = order.Items.Count + 1,
                Barcode = product.Barcode,
                ItemName = product.Name,
                UnitOfMeasureCode = unitCodes[product.UnitOfMeasureId],
                Quantity = requestedItem.Quantity,
                UnitPrice = unitPrice,
                LineSubtotal = lineTotal,
                LineTotal = lineTotal,
                Notes = NormalizeNotes(requestedItem.Notes),
                ComboComponentsSnapshot = snapshots.GetValueOrDefault(product.Id),
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        return OrderResponseMapper.ToResponse(order);
    }

    private static string? NormalizeNotes(string? notes)
    {
        var trimmed = notes?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private async Task<(Branch Branch, UserProfileResponse Profile)> GetBranchContextAsync(Guid businessId, Guid branchId,
        CancellationToken cancellationToken)
    {
        var profile = await profiles.GetCurrentUserAsync(cancellationToken);
        if (profile.BusinessId != businessId || !profile.Branches.Any(branch => branch.Id == branchId))
        {
            throw new NotFoundException("Sede no encontrada", "No existe una sede disponible con ese identificador.");
        }

        var selectedBranch = await branches.FindBranchAsync(businessId, branchId, cancellationToken);
        return (selectedBranch, profile);
    }
}
