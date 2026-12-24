using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Orders;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Orders;

public interface ICustomerOrderService
{
    Task<Result<PlaceOrderResponseModel>> PlaceOrderAsync(
        int userId,
        PlaceOrderRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerOrdersResponseModel>> GetMyOrdersAsync(
        int userId,
        GetCustomerOrdersRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerOrderDetailResponseModel>> GetOrderDetailAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default);

    Task<Result<CancelCustomerOrderResponseModel>> CancelOrderAsync(
        int userId,
        CancelCustomerOrderRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed partial class CustomerOrderService : ICustomerOrderService
{
    private const decimal FreeShippingThreshold = 50000m;
    private const decimal StandardShippingFee = 3000m;
    private const decimal ExpressShippingFee = 5500m;
    private const decimal MmkPerPointDiscount = 10m;
    private const decimal MmkPerEarnedPoint = 1000m;
    private const string LoyaltyEnabledSettingKey = "Loyalty:IsEnabled";
    private const string CustomerOrderMovementType = "CustomerOrder";
    private const string OrderCancellationRestockMovementType = "OrderCancellationRestock";

    private static readonly HashSet<string> SupportedPaymentMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "COD",
        "MMQR"
    };

    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedNamePattern();

    [GeneratedRegex(@"^[0-9]+$")]
    private static partial Regex DigitsOnlyPattern();

    [GeneratedRegex(@"^[0-9]{3}$")]
    private static partial Regex Last3DigitsPattern();

    private readonly AppDbContext _database;
    private readonly CustomerOrderValidationPolicy _validationPolicy;
    private readonly ILogger<CustomerOrderService> _logger;

    public CustomerOrderService(
        AppDbContext database,
        CustomerOrderValidationPolicy validationPolicy,
        ILogger<CustomerOrderService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<PlaceOrderResponseModel>> PlaceOrderAsync(
        int userId,
        PlaceOrderRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<PlaceOrderResponseModel>.UnauthorizedError("Please sign in to place an order.");
            }

            if (request is null)
            {
                return Result<PlaceOrderResponseModel>.ValidationError("Order details are required.");
            }

            var recipientName = request.RecipientName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(recipientName) || !AllowedNamePattern().IsMatch(recipientName))
            {
                return Result<PlaceOrderResponseModel>.ValidationError(
                    "Recipient name is required and must contain English letters only.");
            }

            var phoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(phoneNumber) || !DigitsOnlyPattern().IsMatch(phoneNumber))
            {
                return Result<PlaceOrderResponseModel>.ValidationError(
                    "Phone number is required and must contain digits (0-9) only.");
            }

            var shippingAddress = request.ShippingAddress?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(shippingAddress))
            {
                return Result<PlaceOrderResponseModel>.ValidationError("Delivery address is required.");
            }

            var paymentMethod = request.PaymentMethod?.Trim().ToUpperInvariant() ?? string.Empty;
            if (!SupportedPaymentMethods.Contains(paymentMethod))
            {
                return Result<PlaceOrderResponseModel>.ValidationError("Please select COD or MMQR as your payment method.");
            }

            var transactionRef = request.TransactionReference?.Trim() ?? string.Empty;
            var screenshotUrl = request.ScreenshotUrl?.Trim() ?? string.Empty;
            if (string.Equals(paymentMethod, "MMQR", StringComparison.OrdinalIgnoreCase))
            {
                if (!Last3DigitsPattern().IsMatch(transactionRef))
                {
                    return Result<PlaceOrderResponseModel>.ValidationError(
                        "Please enter the last 3 digits of your MMQR transaction ID.");
                }

                if (string.IsNullOrWhiteSpace(screenshotUrl))
                {
                    return Result<PlaceOrderResponseModel>.ValidationError(
                        "Please upload your MMQR transaction receipt screenshot.");
                }
            }

            var cart = await _database.TblCarts
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken);

            if (cart is null)
            {
                return Result<PlaceOrderResponseModel>.ValidationError("Your shopping bag is empty.");
            }

            var cartItems = await _database.TblCartItems
                .Where(i => i.CartId == cart.CartId && !i.IsDeleted)
                .ToListAsync(cancellationToken);

            if (cartItems.Count == 0)
            {
                return Result<PlaceOrderResponseModel>.ValidationError("Your shopping bag is empty.");
            }

            var variantIds = cartItems.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .Where(v => variantIds.Contains(v.VariantId) && !v.IsDeleted)
                .ToListAsync(cancellationToken);

            var productIds = variants.Select(v => v.ProductId).Distinct().ToList();
            var products = await _database.TblProducts
                .AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId) && !p.IsDeleted && p.IsActive && !p.IsArchived)
                .ToListAsync(cancellationToken);

            var colors = await _database.TblColors.AsNoTracking().Where(c => !c.IsDeleted).ToListAsync(cancellationToken);
            var sizes = await _database.TblSizes.AsNoTracking().Where(s => !s.IsDeleted).ToListAsync(cancellationToken);

            var variantMap = variants.ToDictionary(v => v.VariantId);
            var productMap = products.ToDictionary(p => p.ProductId);
            var colorMap = colors.ToDictionary(c => c.ColorId);
            var sizeMap = sizes.ToDictionary(s => s.SizeId);

            decimal itemsSubtotal = 0m;
            var orderItems = new List<TblOrderItem>(cartItems.Count);

            foreach (var cartItem in cartItems)
            {
                if (!variantMap.TryGetValue(cartItem.VariantId, out var variant)
                    || !productMap.TryGetValue(variant.ProductId, out var product))
                {
                    return Result<PlaceOrderResponseModel>.ValidationError(
                        "One or more items in your bag are no longer available.");
                }

                var availableStock = Math.Max(0, variant.StockQuantity - variant.ReservedQuantity);
                if (cartItem.Quantity <= 0 || cartItem.Quantity > availableStock)
                {
                    return Result<PlaceOrderResponseModel>.ValidationError(
                        $"{product.ProductName} only has {availableStock} item(s) available in stock.");
                }

                var unitPrice = variant.Price > 0 ? variant.Price : product.BasePrice;
                var lineSubtotal = unitPrice * cartItem.Quantity;
                itemsSubtotal += lineSubtotal;

                variant.ReservedQuantity += cartItem.Quantity;
                variant.UpdatedAt = DateTime.UtcNow;

                orderItems.Add(new TblOrderItem
                {
                    VariantId = variant.VariantId,
                    ProductName = product.ProductName,
                    ProductCode = product.ProductCode,
                    Sku = variant.Sku,
                    ColorName = colorMap.GetValueOrDefault(variant.ColorId)?.ColorName ?? string.Empty,
                    SizeName = sizeMap.GetValueOrDefault(variant.SizeId)?.SizeName ?? string.Empty,
                    UnitPrice = unitPrice,
                    Quantity = cartItem.Quantity,
                    Subtotal = lineSubtotal
                });
            }

            var shippingFee = CalculateShippingFee(itemsSubtotal, request.ShippingMethod);
            var now = DateTime.UtcNow;

            decimal rewardDiscountAmount = 0m;
            string? appliedRewardName = null;
            TblCustomerClaimedReward? claimedReward = null;
            decimal discountAmount = 0m;
            int pointsRedeemed = 0;
            var orderNotes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

            if (request.ClaimedRewardId.HasValue || request.PointsToRedeem > 0)
            {
                var setting = await _database.TblSystemSettings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

                var isLoyaltyEnabled = setting is null
                    || (bool.TryParse(setting.SettingValue, out var parsedEnabled) && parsedEnabled);

                if (!isLoyaltyEnabled)
                {
                    return Result<PlaceOrderResponseModel>.ValidationError("Loyalty rewards and point redemption are currently disabled.");
                }

                if (request.ClaimedRewardId.HasValue)
                {
                    claimedReward = await _database.TblCustomerClaimedRewards
                        .FirstOrDefaultAsync(
                            c => c.CustomerClaimedRewardId == request.ClaimedRewardId.Value && c.UserId == userId,
                            cancellationToken);

                    if (claimedReward is null || claimedReward.IsUsed)
                    {
                        return Result<PlaceOrderResponseModel>.ValidationError("Selected reward is no longer available or has already been used.");
                    }

                    appliedRewardName = claimedReward.RewardName;
                    string rewardNote;
                    if (string.Equals(claimedReward.RewardType, "FreeShipping", StringComparison.OrdinalIgnoreCase))
                    {
                        shippingFee = 0m;
                        rewardNote = $"[Reward: {claimedReward.RewardName} (Free Delivery)]";
                    }
                    else if (string.Equals(claimedReward.RewardType, "PercentDiscount", StringComparison.OrdinalIgnoreCase)
                             && claimedReward.DiscountPercent is > 0m)
                    {
                        rewardDiscountAmount = Math.Floor(itemsSubtotal * (claimedReward.DiscountPercent.Value / 100m));
                        rewardNote = $"[Reward: {claimedReward.RewardName} (-{rewardDiscountAmount:N0} MMK)]";
                    }
                    else if (string.Equals(claimedReward.RewardType, "FixedDiscount", StringComparison.OrdinalIgnoreCase)
                             && claimedReward.DiscountAmount is > 0m)
                    {
                        rewardDiscountAmount = Math.Min(itemsSubtotal, claimedReward.DiscountAmount.Value);
                        rewardNote = $"[Reward: {claimedReward.RewardName} (-{rewardDiscountAmount:N0} MMK)]";
                    }
                    else
                    {
                        rewardNote = $"[Reward: {claimedReward.RewardName}]";
                    }

                    orderNotes = string.IsNullOrWhiteSpace(orderNotes)
                        ? rewardNote
                        : $"{orderNotes} | {rewardNote}";
                }

                if (request.PointsToRedeem > 0)
                {
                    var loyalty = await _database.TblCustomerLoyaltyPoints
                        .FirstOrDefaultAsync(l => l.UserId == userId, cancellationToken);

                    if (loyalty is null || loyalty.CurrentBalance < request.PointsToRedeem)
                    {
                        return Result<PlaceOrderResponseModel>.ValidationError("Insufficient loyalty points balance.");
                    }

                    var remainingSubtotal = Math.Max(0m, itemsSubtotal - rewardDiscountAmount);
                    var maxRedeemable = (int)Math.Floor(remainingSubtotal / MmkPerPointDiscount);
                    pointsRedeemed = Math.Min(request.PointsToRedeem, maxRedeemable);
                    if (pointsRedeemed > 0)
                    {
                        discountAmount = pointsRedeemed * MmkPerPointDiscount;
                        loyalty.CurrentBalance -= pointsRedeemed;
                        loyalty.UpdatedAt = now;

                        var loyaltyNote = $"[Loyalty: Redeemed {pointsRedeemed} pts (-{discountAmount:N0} MMK)]";
                        orderNotes = string.IsNullOrWhiteSpace(orderNotes)
                            ? loyaltyNote
                            : $"{orderNotes} | {loyaltyNote}";
                    }
                }
            }

            var totalAmount = Math.Max(0m, itemsSubtotal - rewardDiscountAmount - discountAmount) + shippingFee;
            var orderNumber = $"TL-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

            var order = new TblOrder
            {
                UserId = userId,
                AddressId = request.AddressId,
                OrderNumber = orderNumber,
                ShippingRecipientName = recipientName,
                ShippingPhoneNumber = phoneNumber,
                ShippingAddress = shippingAddress,
                TotalAmount = totalAmount,
                OrderStatus = "Pending",
                OrderSource = "Online",
                Notes = orderNotes,
                CreatedAt = now
            };

            foreach (var orderItem in orderItems)
            {
                order.TblOrderItems.Add(orderItem);
            }

            order.TblPayments.Add(new TblPayment
            {
                PaymentMethod = paymentMethod,
                Amount = totalAmount,
                TransactionReference = string.Equals(paymentMethod, "MMQR", StringComparison.OrdinalIgnoreCase) ? transactionRef : null,
                ScreenshotUrl = string.Equals(paymentMethod, "MMQR", StringComparison.OrdinalIgnoreCase) ? screenshotUrl : null,
                PaymentStatus = "Pending",
                CreatedAt = now
            });

            _database.TblOrders.Add(order);

            if (claimedReward is not null)
            {
                claimedReward.IsUsed = true;
                claimedReward.UsedAt = now;
                claimedReward.UsedOrder = order;
            }

            foreach (var cartItem in cartItems)
            {
                cartItem.IsDeleted = true;
                cartItem.DeletedAt = now;
                cartItem.DeletedBy = userId;
            }

            cart.UpdatedAt = now;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] PlaceOrderAsync => Order placed successfully. OrderId={OrderId}, OrderNumber={OrderNumber}, UserId={UserId}",
                order.OrderId,
                order.OrderNumber,
                userId);

            return Result<PlaceOrderResponseModel>.Success(
                new PlaceOrderResponseModel
                {
                    OrderId = order.OrderId,
                    OrderNumber = order.OrderNumber,
                    TotalAmount = order.TotalAmount,
                    PointsDiscountAmount = discountAmount,
                    RewardDiscountAmount = rewardDiscountAmount,
                    AppliedRewardName = appliedRewardName,
                    OrderStatus = order.OrderStatus
                },
                "Thank you! Your TeeLove order has been placed.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] PlaceOrderAsync => Failed placing order for UserId={UserId}", userId);
            return Result<PlaceOrderResponseModel>.SystemError("Could not place your order right now. Please try again.");
        }
    }

    public async Task<Result<GetCustomerOrdersResponseModel>> GetMyOrdersAsync(
        int userId,
        GetCustomerOrdersRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerOrdersResponseModel>.UnauthorizedError("Please sign in to view your orders.");
            }

            request ??= new GetCustomerOrdersRequestModel();
            var pageNo = request.PageNo.NormalizePageNo();
            var pageSize = request.PageSize.NormalizePageSize();

            var query = _database.TblOrders
                .AsNoTracking()
                .Where(o => o.UserId == userId);

            if (!string.IsNullOrWhiteSpace(request.Status)
                && !string.Equals(request.Status, "All", StringComparison.OrdinalIgnoreCase))
            {
                var status = request.Status.Trim();
                query = query.Where(o => o.OrderStatus == status);
            }

            var orders = await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync(cancellationToken);

            var totalCount = orders.Count;
            var pagedOrders = orders
                .Skip(pageNo.GetPageOffset(pageSize))
                .Take(pageSize)
                .ToList();

            var orderIds = pagedOrders.Select(o => o.OrderId).ToList();
            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(i => orderIds.Contains(i.OrderId))
                .ToListAsync(cancellationToken);

            var payments = await _database.TblPayments
                .AsNoTracking()
                .Where(p => orderIds.Contains(p.OrderId))
                .ToListAsync(cancellationToken);

            var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.VariantId))
                .ToListAsync(cancellationToken);
            var productIds = variants.Select(v => v.ProductId).Distinct().ToList();
            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => !i.IsDeleted && productIds.Contains(i.ProductId))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var variantToProduct = variants.ToDictionary(v => v.VariantId, v => v.ProductId);
            var productImageMap = images.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.First().ImageUrl);
            var itemsByOrder = items.GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());
            var paymentsByOrder = payments.GroupBy(p => p.OrderId).ToDictionary(g => g.Key, g => g.First());

            var summaries = pagedOrders.Select(order =>
            {
                itemsByOrder.TryGetValue(order.OrderId, out var orderItems);
                orderItems ??= new List<TblOrderItem>();
                paymentsByOrder.TryGetValue(order.OrderId, out var payment);

                var firstItem = orderItems.FirstOrDefault();
                string? firstImageUrl = null;
                if (firstItem is not null && variantToProduct.TryGetValue(firstItem.VariantId, out var pid))
                {
                    productImageMap.TryGetValue(pid, out firstImageUrl);
                }

                return new CustomerOrderSummaryModel
                {
                    OrderId = order.OrderId,
                    OrderNumber = order.OrderNumber,
                    CreatedAt = order.CreatedAt,
                    TotalAmount = order.TotalAmount,
                    OrderStatus = order.OrderStatus,
                    PaymentMethod = payment?.PaymentMethod ?? "Cash on Delivery",
                    PaymentStatus = payment?.PaymentStatus ?? "Pending",
                    ItemCount = orderItems.Sum(i => i.Quantity),
                    FirstProductName = firstItem?.ProductName,
                    FirstProductImageUrl = firstImageUrl
                };
            }).ToList();

            return Result<GetCustomerOrdersResponseModel>.Success(
                new GetCustomerOrdersResponseModel
                {
                    Orders = summaries,
                    TotalCount = totalCount,
                    PageNo = pageNo,
                    PageSize = pageSize
                },
                "Orders loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetMyOrdersAsync => Failed loading orders for UserId={UserId}", userId);
            return Result<GetCustomerOrdersResponseModel>.SystemError("Unable to load your orders right now.");
        }
    }

    public async Task<Result<GetCustomerOrderDetailResponseModel>> GetOrderDetailAsync(
        int userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerOrderDetailResponseModel>.UnauthorizedError("Please sign in to view order details.");
            }

            if (orderId <= 0)
            {
                return Result<GetCustomerOrderDetailResponseModel>.ValidationError("Invalid order identifier.");
            }

            var order = await _database.TblOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderId == orderId && o.UserId == userId, cancellationToken);

            if (order is null)
            {
                return Result<GetCustomerOrderDetailResponseModel>.NotFoundError("Order not found.");
            }

            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == order.OrderId)
                .ToListAsync(cancellationToken);

            var payment = await _database.TblPayments
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.OrderId == order.OrderId, cancellationToken);

            return Result<GetCustomerOrderDetailResponseModel>.Success(
                new GetCustomerOrderDetailResponseModel
                {
                    Order = new CustomerOrderDetailModel
                    {
                        OrderId = order.OrderId,
                        OrderNumber = order.OrderNumber,
                        CreatedAt = order.CreatedAt,
                        UpdatedAt = order.UpdatedAt,
                        OrderStatus = order.OrderStatus,
                        ShippingRecipientName = order.ShippingRecipientName,
                        ShippingPhoneNumber = order.ShippingPhoneNumber,
                        ShippingAddress = order.ShippingAddress,
                        Notes = order.Notes,
                        CancelReason = order.CancelReason,
                        TotalAmount = order.TotalAmount,
                        EstimatedPointsEarned = Math.Floor(order.TotalAmount / MmkPerEarnedPoint),
                        Items = items.Select(i => new CustomerOrderItemModel
                        {
                            OrderItemId = i.OrderItemId,
                            VariantId = i.VariantId,
                            ProductName = i.ProductName,
                            SizeName = i.SizeName,
                            ColorName = i.ColorName,
                            Sku = i.Sku,
                            UnitPrice = i.UnitPrice,
                            Quantity = i.Quantity,
                            Subtotal = i.Subtotal ?? (i.UnitPrice * i.Quantity)
                        }).ToList(),
                        Payment = payment is null
                            ? null
                            : new CustomerPaymentInfoModel
                            {
                                PaymentMethod = payment.PaymentMethod,
                                Amount = payment.Amount,
                                PaymentStatus = payment.PaymentStatus,
                                TransactionReference = payment.TransactionReference,
                                ScreenshotUrl = payment.ScreenshotUrl,
                                PaidAt = payment.PaidAt
                            }
                    }
                },
                "Order details loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetOrderDetailAsync => Failed loading order {OrderId}", orderId);
            return Result<GetCustomerOrderDetailResponseModel>.SystemError("Unable to load order details right now.");
        }
    }

    public async Task<Result<CancelCustomerOrderResponseModel>> CancelOrderAsync(
        int userId,
        CancelCustomerOrderRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<CancelCustomerOrderResponseModel>.UnauthorizedError("Please sign in to cancel an order.");
            }

            var validation = _validationPolicy.ValidateCancelOrder(request);
            if (!validation.IsSuccess)
            {
                return Result<CancelCustomerOrderResponseModel>.ValidationError(validation.Message);
            }

            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var order = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == request.OrderId && o.UserId == userId, cancellationToken);

            if (order is null)
            {
                return Result<CancelCustomerOrderResponseModel>.NotFoundError("Order was not found.");
            }

            var statusValidation = _validationPolicy.ValidateCancellableStatus(order.OrderStatus);
            if (!statusValidation.IsSuccess)
            {
                return Result<CancelCustomerOrderResponseModel>.ValidationError(statusValidation.Message);
            }

            var cleanReason = request.CancelReason.Trim();
            var nowUtc = DateTime.UtcNow;

            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(oi => oi.OrderId == order.OrderId)
                .ToListAsync(cancellationToken);

            var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .Where(v => variantIds.Contains(v.VariantId))
                .ToDictionaryAsync(v => v.VariantId, cancellationToken);

            var wasDeducted = await _database.TblStockMovements
                .AsNoTracking()
                .AnyAsync(
                    sm => sm.OrderId == order.OrderId && sm.MovementType == CustomerOrderMovementType,
                    cancellationToken);

            var alreadyRestocked = await _database.TblStockMovements
                .AsNoTracking()
                .AnyAsync(
                    sm => sm.OrderId == order.OrderId && sm.MovementType == OrderCancellationRestockMovementType,
                    cancellationToken);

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
                        MovementType = OrderCancellationRestockMovementType,
                        PreviousQuantity = previousQty,
                        QuantityChanged = item.Quantity,
                        NewQuantity = variant.StockQuantity,
                        Reason = $"Customer cancelled order {order.OrderNumber}: {cleanReason}",
                        OrderId = order.OrderId,
                        PerformedBy = userId,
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
            order.CancelReason = cleanReason;
            order.CancelledAt = nowUtc;
            order.CancelledBy = userId;
            order.UpdatedAt = nowUtc;

            var pendingPayment = await _database.TblPayments
                .FirstOrDefaultAsync(
                    p => p.OrderId == order.OrderId && (p.PaymentStatus == "Pending" || p.PaymentStatus == "Submitted"),
                    cancellationToken);

            if (pendingPayment is not null)
            {
                pendingPayment.PaymentStatus = "Failed";
                pendingPayment.UpdatedAt = nowUtc;
            }

            var usedReward = await _database.TblCustomerClaimedRewards
                .FirstOrDefaultAsync(
                    r => r.UserId == userId && r.UsedOrderId == order.OrderId && r.IsUsed,
                    cancellationToken);

            if (usedReward is not null)
            {
                usedReward.IsUsed = false;
                usedReward.UsedAt = null;
                usedReward.UsedOrderId = null;
            }

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "[Customer_Domain] CancelOrderAsync => Customer cancelled order. OrderId={OrderId}, OrderNumber={OrderNumber}, UserId={UserId}",
                order.OrderId,
                order.OrderNumber,
                userId);

            return Result<CancelCustomerOrderResponseModel>.Success(
                new CancelCustomerOrderResponseModel
                {
                    OrderId = order.OrderId,
                    OrderNumber = order.OrderNumber,
                    OrderStatus = order.OrderStatus,
                    CancelReason = cleanReason,
                    CancelledAt = nowUtc
                },
                $"Order {order.OrderNumber} has been cancelled.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<CancelCustomerOrderResponseModel>.ConflictValidationError(
                "Order state changed while cancelling. Please refresh and try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Customer_Domain] CancelOrderAsync => Failed cancelling order. OrderId={OrderId}, UserId={UserId}",
                request?.OrderId ?? 0,
                userId);
            return Result<CancelCustomerOrderResponseModel>.SystemError("Could not cancel your order right now. Please try again.");
        }
    }

    private static decimal CalculateShippingFee(decimal subtotal, string? shippingMethod)
    {
        if (string.Equals(shippingMethod, "Express", StringComparison.OrdinalIgnoreCase))
        {
            return ExpressShippingFee;
        }

        return subtotal >= FreeShippingThreshold ? 0m : StandardShippingFee;
    }
}
