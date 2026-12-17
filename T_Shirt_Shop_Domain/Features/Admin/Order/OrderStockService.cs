using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Inventory;
using T_Shirt_Shop_Model.Features.Orders;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Order;

public interface IOrderStockService
{
    Task<Result<CreateOrderResponseModel>> CreateOrderWithReservationAsync(
        CreateOrderRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> FinalizeStockDeductionAsync(
        int orderId,
        int actingUserId = 0,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> ReleaseOrRestockOrderAsync(
        int orderId,
        string reason,
        int actingUserId = 0,
        CancellationToken cancellationToken = default);
}

public sealed class OrderStockService : IOrderStockService
{
    private readonly AppDbContext _database;
    private readonly ILogger<OrderStockService> _logger;

    public OrderStockService(AppDbContext database, ILogger<OrderStockService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<CreateOrderResponseModel>> CreateOrderWithReservationAsync(
        CreateOrderRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null || request.UserId <= 0 || request.Items.Count == 0)
            {
                return Result<CreateOrderResponseModel>.ValidationError("Order items and customer are required.");
            }

            if (string.IsNullOrWhiteSpace(request.ShippingRecipientName)
                || string.IsNullOrWhiteSpace(request.ShippingPhoneNumber)
                || string.IsNullOrWhiteSpace(request.ShippingAddress))
            {
                return Result<CreateOrderResponseModel>.ValidationError("Shipping recipient, phone, and address are required.");
            }

            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var variantIds = request.Items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .Where(v => variantIds.Contains(v.VariantId) && !v.IsDeleted)
                .ToListAsync(cancellationToken);

            var variantMap = variants.ToDictionary(v => v.VariantId);
            var productIds = variants.Select(v => v.ProductId).Distinct().ToList();
            var products = await _database.TblProducts
                .AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId) && !p.IsDeleted)
                .ToDictionaryAsync(p => p.ProductId, cancellationToken);

            var colorIds = variants.Select(v => v.ColorId).Distinct().ToList();
            var sizeIds = variants.Select(v => v.SizeId).Distinct().ToList();
            var colors = await _database.TblColors.AsNoTracking()
                .Where(c => colorIds.Contains(c.ColorId))
                .ToDictionaryAsync(c => c.ColorId, c => c.ColorName, cancellationToken);
            var sizes = await _database.TblSizes.AsNoTracking()
                .Where(s => sizeIds.Contains(s.SizeId))
                .ToDictionaryAsync(s => s.SizeId, s => s.SizeName, cancellationToken);

            decimal totalAmount = 0m;
            var orderItems = new List<TblOrderItem>();

            foreach (var item in request.Items)
            {
                if (item.Quantity <= 0)
                {
                    return Result<CreateOrderResponseModel>.ValidationError("Order quantity must be positive.");
                }

                if (!variantMap.TryGetValue(item.VariantId, out var variant))
                {
                    return Result<CreateOrderResponseModel>.NotFoundError("Selected product variant was not found.");
                }

                if (!products.TryGetValue(variant.ProductId, out var product) || !product.IsActive || product.IsArchived)
                {
                    return Result<CreateOrderResponseModel>.ValidationError(
                        $"Product for SKU '{variant.Sku}' is no longer available for purchase.");
                }

                var available = variant.StockQuantity - variant.ReservedQuantity;
                if (available < item.Quantity)
                {
                    return Result<CreateOrderResponseModel>.ValidationError(
                        $"Insufficient stock for SKU '{variant.Sku}'. Available: {Math.Max(0, available)}.");
                }

                variant.ReservedQuantity += item.Quantity;
                variant.UpdatedAt = DateTime.UtcNow;

                totalAmount += variant.Price * item.Quantity;

                orderItems.Add(new TblOrderItem
                {
                    VariantId = variant.VariantId,
                    ProductName = product.ProductName,
                    ProductCode = product.ProductCode,
                    Sku = variant.Sku,
                    ColorName = colors.GetValueOrDefault(variant.ColorId, string.Empty),
                    SizeName = sizes.GetValueOrDefault(variant.SizeId, string.Empty),
                    UnitPrice = variant.Price,
                    Quantity = item.Quantity
                });
            }

            var nowUtc = DateTime.UtcNow;
            var order = new TblOrder
            {
                UserId = request.UserId,
                AddressId = request.AddressId,
                OrderNumber = $"ORD-{nowUtc:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}",
                ShippingRecipientName = request.ShippingRecipientName.Trim(),
                ShippingPhoneNumber = request.ShippingPhoneNumber.Trim(),
                ShippingAddress = request.ShippingAddress.Trim(),
                TotalAmount = totalAmount,
                OrderStatus = "Pending",
                CreatedAt = nowUtc
            };

            _database.TblOrders.Add(order);
            await _database.SaveChangesAsync(cancellationToken);

            foreach (var orderItem in orderItems)
            {
                orderItem.OrderId = order.OrderId;
                _database.TblOrderItems.Add(orderItem);
            }

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<CreateOrderResponseModel>.Success(new CreateOrderResponseModel
            {
                OrderId = order.OrderId,
                UserId = order.UserId,
                AddressId = order.AddressId,
                OrderNumber = order.OrderNumber,
                ShippingRecipientName = order.ShippingRecipientName,
                ShippingPhoneNumber = order.ShippingPhoneNumber,
                ShippingAddress = order.ShippingAddress,
                TotalAmount = order.TotalAmount,
                OrderStatus = order.OrderStatus,
                CreatedAt = order.CreatedAt
            }, "Order submitted and stock reserved.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<CreateOrderResponseModel>.ConflictValidationError(
                "Inventory changed while placing the order. Please review your cart and try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] CreateOrderWithReservationAsync => Failed creating order.");
            return Result<CreateOrderResponseModel>.SystemError("Could not place the order. Please try again.");
        }
    }

    public async Task<Result<bool>> FinalizeStockDeductionAsync(
        int orderId,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var order = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

            if (order is null)
            {
                return Result<bool>.NotFoundError("Order was not found.");
            }

            if (string.Equals(order.OrderStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Result<bool>.ValidationError("Cancelled orders cannot deduct stock.");
            }

            var alreadyDeducted = await _database.TblStockMovements
                .AsNoTracking()
                .AnyAsync(sm => sm.OrderId == orderId && sm.MovementType == StockMovementTypes.CustomerOrder, cancellationToken);

            if (alreadyDeducted)
            {
                return Result<bool>.Success(true, "Stock was already deducted for this order.");
            }

            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(oi => oi.OrderId == orderId)
                .ToListAsync(cancellationToken);

            var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .Where(v => variantIds.Contains(v.VariantId))
                .ToDictionaryAsync(v => v.VariantId, cancellationToken);

            var nowUtc = DateTime.UtcNow;
            foreach (var item in items)
            {
                if (!variants.TryGetValue(item.VariantId, out var variant))
                {
                    continue;
                }

                var previousQty = variant.StockQuantity;
                if (previousQty < item.Quantity)
                {
                    return Result<bool>.ValidationError(
                        $"Insufficient physical stock for SKU '{variant.Sku}' to finalize order.");
                }

                variant.StockQuantity = previousQty - item.Quantity;
                variant.ReservedQuantity = Math.Max(0, variant.ReservedQuantity - item.Quantity);
                variant.UpdatedAt = nowUtc;

                _database.TblStockMovements.Add(new TblStockMovement
                {
                    VariantId = variant.VariantId,
                    ProductId = variant.ProductId,
                    MovementType = StockMovementTypes.CustomerOrder,
                    PreviousQuantity = previousQty,
                    QuantityChanged = -item.Quantity,
                    NewQuantity = variant.StockQuantity,
                    Reason = $"Order {order.OrderNumber} confirmed/paid.",
                    OrderId = order.OrderId,
                    PerformedBy = actingUserId > 0 ? actingUserId : null,
                    CreatedAt = nowUtc
                });
            }

            if (string.Equals(order.OrderStatus, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                order.OrderStatus = "Confirmed";
                order.UpdatedAt = nowUtc;
            }

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<bool>.Success(true, "Order stock finalized.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<bool>.ConflictValidationError("Concurrent stock update detected. Please retry.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] FinalizeStockDeductionAsync => Failed finalizing stock. OrderId={OrderId}", orderId);
            return Result<bool>.SystemError("Could not finalize order stock.");
        }
    }

    public async Task<Result<bool>> ReleaseOrRestockOrderAsync(
        int orderId,
        string reason,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var order = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == orderId, cancellationToken);

            if (order is null)
            {
                return Result<bool>.NotFoundError("Order was not found.");
            }

            if (string.Equals(order.OrderStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Result<bool>.Success(true, "Order is already cancelled.");
            }

            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(oi => oi.OrderId == orderId)
                .ToListAsync(cancellationToken);

            var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .Where(v => variantIds.Contains(v.VariantId))
                .ToDictionaryAsync(v => v.VariantId, cancellationToken);

            var wasDeducted = await _database.TblStockMovements
                .AsNoTracking()
                .AnyAsync(sm => sm.OrderId == orderId && sm.MovementType == StockMovementTypes.CustomerOrder, cancellationToken);

            var alreadyRestocked = await _database.TblStockMovements
                .AsNoTracking()
                .AnyAsync(sm => sm.OrderId == orderId && sm.MovementType == StockMovementTypes.OrderCancellationRestock, cancellationToken);

            var nowUtc = DateTime.UtcNow;
            foreach (var item in items)
            {
                if (!variants.TryGetValue(item.VariantId, out var variant))
                {
                    continue;
                }

                if (wasDeducted && !alreadyRestocked)
                {
                    var previousQty = variant.StockQuantity;
                    variant.StockQuantity = previousQty + item.Quantity;
                    variant.UpdatedAt = nowUtc;

                    _database.TblStockMovements.Add(new TblStockMovement
                    {
                        VariantId = variant.VariantId,
                        ProductId = variant.ProductId,
                        MovementType = StockMovementTypes.OrderCancellationRestock,
                        PreviousQuantity = previousQty,
                        QuantityChanged = item.Quantity,
                        NewQuantity = variant.StockQuantity,
                        Reason = string.IsNullOrWhiteSpace(reason) ? $"Order {order.OrderNumber} cancelled." : reason.Trim(),
                        OrderId = order.OrderId,
                        PerformedBy = actingUserId > 0 ? actingUserId : null,
                        CreatedAt = nowUtc
                    });
                }
                else if (!wasDeducted)
                {
                    variant.ReservedQuantity = Math.Max(0, variant.ReservedQuantity - item.Quantity);
                    variant.UpdatedAt = nowUtc;
                }
            }

            order.OrderStatus = "Cancelled";
            order.UpdatedAt = nowUtc;

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result<bool>.Success(true, "Order cancelled and stock released.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<bool>.ConflictValidationError("Concurrent stock update detected. Please retry.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] ReleaseOrRestockOrderAsync => Failed releasing stock. OrderId={OrderId}", orderId);
            return Result<bool>.SystemError("Could not cancel order and release stock.");
        }
    }
}
