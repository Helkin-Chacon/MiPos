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
    private const int MaximumNotesLength = 500;

    public async Task<OrderResponse> CreateOrderAsync(Guid businessId, Guid branchId, CreateOrderRequest request, DateTime addedAt,
        CancellationToken cancellationToken)
    {
        var (branch, profile) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var orderType = (OrderType)(request.OrderTypeId ?? (int)OrderType.DineIn);
        if (orderType == OrderType.DineIn)
        {
            await EnsureTableAvailableAsync(branch, request.TableId, cancellationToken);
        }
        else if (orderType != OrderType.Takeaway || !branch.TakeawayEnabled || request.TableId.HasValue)
        {
            throw new BusinessValidationException("Tipo de pedido inválido",
                "Selecciona En el local con una mesa o Para llevar sin mesa en una sede que lo permita.");
        }

        var now = DateTime.UtcNow;
        var order = new Order
        {
            Id = Guid.NewGuid(),
            BusinessId = businessId,
            BranchId = branchId,
            RestaurantTableId = request.TableId,
            OrderTypeId = (int)orderType,
            OpenedByUserId = profile.Id,
            CurrencyCode = string.Empty,
            OpenedAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };

        await AddItemsAsync(order, request.Items, profile, addedAt, now, cancellationToken);
        var response = OrderResponseMapper.ToResponse(order, branch);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        response.Number = order.Number;
        return response;
    }

    public async Task<OrderResponse> AddOrderItemAsync(Guid businessId, Guid branchId, Guid orderId,
        CreateOrderItemRequest request, DateTime addedAt, CancellationToken cancellationToken)
    {
        var (branch, profile) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var order = await FindOpenOrderAsync(businessId, branchId, orderId, cancellationToken);
        var now = DateTime.UtcNow;
        await AddItemsAsync(order, [request], profile, addedAt, now, cancellationToken);
        return await SaveOrderAsync(order, branch, now, cancellationToken);
    }

    public async Task<OrderResponse> RemoveOrderItemAsync(Guid businessId, Guid branchId, Guid orderId, Guid itemId,
        CancellationToken cancellationToken)
    {
        var (branch, _) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var order = await FindOpenOrderAsync(businessId, branchId, orderId, cancellationToken);
        var item = FindActiveItem(order, itemId);

        var now = DateTime.UtcNow;
        item.Status = OrderItem.CanceledStatus;
        item.UpdatedAt = now;
        item.Version++;
        return await SaveOrderAsync(order, branch, now, cancellationToken);
    }

    public async Task<OrderResponse> EditOrderItemAsync(Guid businessId, Guid branchId, Guid orderId, Guid itemId,
        EditOrderItemRequest request, CancellationToken cancellationToken)
    {
        var (branch, _) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var order = await FindOpenOrderAsync(businessId, branchId, orderId, cancellationToken);
        var item = FindActiveItem(order, itemId);
        if (request.Quantity is null && request.IsTakeaway is null)
        {
            throw new BusinessValidationException("Línea sin cambios", "Envía la cantidad o el estado Para llevar.");
        }

        if (request.Quantity is decimal quantity)
        {
            if (quantity <= 0 || decimal.Round(quantity, 4) != quantity)
            {
                throw new BusinessValidationException("Cantidad inválida", "La cantidad debe ser positiva y admitir hasta cuatro decimales.");
            }

            var total = OrderPricing.CalculateLineTotal(item.UnitPrice, quantity);
            item.Quantity = quantity;
            item.LineSubtotal = total;
            item.LineTotal = total;
        }

        if (request.IsTakeaway is bool isTakeaway)
        {
            EnsureTakeawaySelection(order, isTakeaway);
            item.IsTakeaway = isTakeaway;
        }

        var now = DateTime.UtcNow;
        item.UpdatedAt = now;
        item.Version++;
        return await SaveOrderAsync(order, branch, now, cancellationToken);
    }

    public async Task<OrderResponse> SetOrderTakeawayAsync(Guid businessId, Guid branchId, Guid orderId,
        SetOrderTakeawayRequest request, CancellationToken cancellationToken)
    {
        var (branch, _) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var order = await FindOpenOrderAsync(businessId, branchId, orderId, cancellationToken);
        EnsureTakeawaySelection(order, request.IsTakeaway);
        var now = DateTime.UtcNow;

        foreach (var item in order.Items.Where(item => item.Status == OrderItem.ActiveStatus &&
            item.IsTakeaway != request.IsTakeaway))
        {
            item.IsTakeaway = request.IsTakeaway;
            item.UpdatedAt = now;
            item.Version++;
        }

        return await SaveOrderAsync(order, branch, now, cancellationToken);
    }

    public async Task<OrderResponse> CancelOrderAsync(Guid businessId, Guid branchId, Guid orderId,
        CancellationToken cancellationToken)
    {
        var (branch, profile) = await GetBranchContextAsync(businessId, branchId, cancellationToken);
        var order = await FindOpenOrderAsync(businessId, branchId, orderId, cancellationToken);
        var now = DateTime.UtcNow;
        order.Status = Order.CanceledStatus;
        order.ClosedAt = now;
        order.ClosedByUserId = profile.Id;
        return await SaveOrderAsync(order, branch, now, cancellationToken);
    }

    private async Task<OrderResponse> SaveOrderAsync(Order order, Branch branch, DateTime now, CancellationToken cancellationToken)
    {
        order.UpdatedAt = now;
        order.Version++;
        var response = OrderResponseMapper.ToResponse(order, branch);
        await dbContext.SaveChangesAsync(cancellationToken);
        return response;
    }

    private async Task EnsureTableAvailableAsync(Branch branch, Guid? tableId, CancellationToken cancellationToken)
    {
        if (!branch.UsesTables || !branch.DineInEnabled)
        {
            throw new BusinessValidationException("Pedidos en mesa desactivados", "La sede no tiene habilitados los pedidos en mesa.");
        }

        if (!await dbContext.RestaurantTables.AnyAsync(table => table.Id == tableId && table.BusinessId == branch.BusinessId &&
            table.BranchId == branch.Id && table.IsActive, cancellationToken))
        {
            throw new NotFoundException("Mesa no encontrada", "No existe una mesa activa con ese identificador en la sede.");
        }

        if (await dbContext.Orders.AnyAsync(order => order.BusinessId == branch.BusinessId && order.BranchId == branch.Id &&
            order.RestaurantTableId == tableId && order.Status == Order.OpenStatus, cancellationToken))
        {
            throw new ConflictException("Mesa ocupada", "La mesa ya tiene un pedido abierto.");
        }
    }

    private static void EnsureTakeawaySelection(Order order, bool isTakeaway)
    {
        if (!isTakeaway && order.OrderTypeId == (int)OrderType.Takeaway)
        {
            throw new BusinessValidationException("Pedido para llevar", "Todas las líneas de un pedido para llevar deben conservar esa modalidad.");
        }
    }

    private static OrderItem FindActiveItem(Order order, Guid itemId) =>
        order.Items.SingleOrDefault(item => item.Id == itemId && item.Status == OrderItem.ActiveStatus)
        ?? throw new NotFoundException("Línea no encontrada", "No existe una línea activa con ese identificador en el pedido.");

    private async Task<Order> FindOpenOrderAsync(Guid businessId, Guid branchId, Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.Include(order => order.Items).SingleOrDefaultAsync(order =>
            order.Id == orderId && order.BusinessId == businessId && order.BranchId == branchId, cancellationToken)
            ?? throw new NotFoundException("Pedido no encontrado", "No existe un pedido con ese identificador en la sede.");

        if (order.Status != Order.OpenStatus)
        {
            throw new ConflictException("Pedido cerrado", "Solo se pueden modificar pedidos abiertos.");
        }

        return order;
    }

    private async Task AddItemsAsync(Order order, IReadOnlyList<CreateOrderItemRequest> items, UserProfileResponse profile,
        DateTime addedAt, DateTime now, CancellationToken cancellationToken)
    {
        if (items.Count == 0 || items.Any(item =>
            item is null || item.ProductId == Guid.Empty || item.Quantity <= 0 || decimal.Round(item.Quantity, 4) != item.Quantity))
        {
            throw new BusinessValidationException("Pedido inválido", "Incluye productos y cantidades positivas con hasta cuatro decimales.");
        }

        if (items.Any(item => item.Notes?.Trim().Length > MaximumNotesLength))
        {
            throw new BusinessValidationException("Indicaciones inválidas",
                $"Las indicaciones por producto no pueden superar {MaximumNotesLength} caracteres.");
        }

        var productIds = items.Select(item => item.ProductId).Distinct().ToArray();
        var sellable = await products.GetSellableProductsByIdsAsync(order.BusinessId, order.BranchId, productIds, cancellationToken);
        if (sellable.Count != productIds.Length)
        {
            throw new BusinessValidationException("Producto no disponible", "El pedido contiene artículos que no están disponibles para la venta en la sede.");
        }

        var productById = sellable.ToDictionary(product => product.Id);
        var categoryIds = sellable.Select(product => product.CategoryId).OfType<Guid>().Distinct().ToArray();
        var categoryNames = await dbContext.Categories.AsNoTracking()
            .Where(category => category.BusinessId == order.BusinessId && categoryIds.Contains(category.Id))
            .ToDictionaryAsync(category => category.Id, category => category.Name, cancellationToken);
        var unitIds = sellable.Select(product => product.UnitOfMeasureId).Distinct().ToArray();
        var unitCodes = await dbContext.Typologies.AsNoTracking()
            .Where(unit => unit.GroupId == (int)TypologyGroup.UnitOfMeasure && unitIds.Contains(unit.Id))
            .ToDictionaryAsync(unit => unit.Id, unit => unit.Code, cancellationToken);
        var components = await (
            from component in dbContext.ComboComponents.AsNoTracking()
            join product in dbContext.Products.AsNoTracking()
                on new { Id = component.ProductId, component.BusinessId } equals new { product.Id, product.BusinessId }
            where component.BusinessId == order.BusinessId && productIds.Contains(component.ComboId)
            orderby component.SortOrder
            select new
            {
                component.ComboId,
                Item = new ComboComponentResponse { ProductId = product.Id, Name = product.Name, Quantity = component.Quantity }
            }).ToListAsync(cancellationToken);
        var snapshots = components.GroupBy(component => component.ComboId).ToDictionary(group => group.Key,
            group => JsonSerializer.Serialize(group.Select(component => component.Item), JsonSerializerOptions.Web));

        if (order.Items.Count == 0)
        {
            order.CurrencyCode = sellable[0].CurrencyCode;
        }

        var lineNumber = order.Items.Select(item => item.LineNumber).DefaultIfEmpty().Max();
        foreach (var requestedItem in items)
        {
            var product = productById[requestedItem.ProductId];
            var unitPrice = product.Price!.Value;
            var lineTotal = OrderPricing.CalculateLineTotal(unitPrice, requestedItem.Quantity);

            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                BusinessId = order.BusinessId,
                OrderId = order.Id,
                ProductId = product.Id,
                CategoryId = product.CategoryId,
                CategoryName = product.CategoryId is Guid categoryId ? categoryNames.GetValueOrDefault(categoryId) : null,
                IsTakeaway = order.OrderTypeId == (int)OrderType.Takeaway || requestedItem.IsTakeaway,
                UserId = profile.Id,
                AddedByName = $"{profile.FirstName} {profile.LastName}".Trim(),
                AddedByRoleName = profile.RoleName,
                AddedAt = addedAt,
                LineNumber = ++lineNumber,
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
