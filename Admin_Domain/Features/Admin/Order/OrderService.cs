using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Domain.Features.Admin.Loyalty;
using Admin_Domain.Features.Admin.Notification;
using Admin_Domain.Features.Admin.User;
using Admin_Model.Features.Loyalty;
using Admin_Model.Features.Notifications;
using Admin_Model.Features.Orders;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Order;

public interface IOrderService
{
    Task<Result<GetOrderSummaryResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<Result<GetOrdersPagedListResponseModel>> GetPagedListAsync(GetOrdersPagedListRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<GetOrderDetailResponseModel>> GetDetailAsync(int orderId, CancellationToken cancellationToken = default);
    Task<Result<GetOrderCustomersResponseModel>> GetCustomersAsync(GetOrderCustomersRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<GetOrderableVariantsResponseModel>> GetOrderableVariantsAsync(GetOrderableVariantsRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<CreateOrderResponseModel>> CreatePhoneOrderAsync(AdminCreatePhoneOrderRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<UpdateOrderStatusResponseModel>> UpdateStatusAsync(UpdateOrderStatusRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<CancelOrderResponseModel>> CancelOrderAsync(CancelOrderRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
}

public sealed class OrderService : IOrderService
{
    private readonly AppDbContext _database;
    private readonly OrderValidationPolicy _validationPolicy;
    private readonly IOrderStockService _orderStockService;
    private readonly ILoyaltyPointService _loyaltyPointService;
    private readonly IFirebaseNotificationService _notificationService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        AppDbContext database,
        OrderValidationPolicy validationPolicy,
        IOrderStockService orderStockService,
        ILoyaltyPointService loyaltyPointService,
        IFirebaseNotificationService notificationService,
        ILogger<OrderService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _orderStockService = orderStockService;
        _loyaltyPointService = loyaltyPointService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<Result<GetOrderSummaryResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var records = await _database.Database
                .SqlQuery<GetOrderSummaryResponseModel>($"EXEC dbo.sp_GetOrderSummaryCounts")
                .ToListAsync(cancellationToken);

            return Result<GetOrderSummaryResponseModel>.Success(
                records.FirstOrDefault() ?? new GetOrderSummaryResponseModel());
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetSummaryAsync => Failed loading order summary.");
            return Result<GetOrderSummaryResponseModel>.SystemError("Could not load order summary.");
        }
    }

    public async Task<Result<GetOrdersPagedListResponseModel>> GetPagedListAsync(
        GetOrdersPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetOrdersPagedListResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var searchTerm = string.IsNullOrWhiteSpace(request.SearchTerm) ? null : request.SearchTerm.Trim();
            var statusFilter = string.IsNullOrWhiteSpace(request.StatusFilter) ? OrderStatusFilters.All : request.StatusFilter.Trim();

            var rows = await _database.Database
                .SqlQuery<OrderListRecord>(
                    $"EXEC dbo.sp_GetOrdersPagedList @SearchTerm = {searchTerm}, @StatusFilter = {statusFilter}, @PageNo = {pageNo}, @PageSize = {request.PageSize}")
                .ToListAsync(cancellationToken);

            var totalCount = rows.FirstOrDefault()?.TotalCount ?? 0;
            var items = rows.Select(r => new OrderListItemModel
            {
                OrderId = r.OrderId,
                OrderNumber = r.OrderNumber,
                UserId = r.UserId,
                CustomerName = r.CustomerName,
                CustomerEmail = r.CustomerEmail,
                ShippingRecipientName = r.ShippingRecipientName,
                ShippingPhoneNumber = r.ShippingPhoneNumber,
                TotalAmount = r.TotalAmount,
                OrderStatus = r.OrderStatus,
                OrderSource = r.OrderSource,
                CancelReason = r.CancelReason,
                CancelledAt = r.CancelledAt,
                CancelledByName = r.CancelledByName,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                TotalItems = r.TotalItems,
                PaymentMethod = r.PaymentMethod,
                PaymentStatus = r.PaymentStatus
            }).ToList();

            return Result<GetOrdersPagedListResponseModel>.Success(new GetOrdersPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo.ClampPageNo(totalCount, request.PageSize),
                PageSize = request.PageSize
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetPagedListAsync => Failed loading orders.");
            return Result<GetOrdersPagedListResponseModel>.SystemError("Could not load orders.");
        }
    }

    public async Task<Result<GetOrderDetailResponseModel>> GetDetailAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (orderId <= 0)
            {
                return Result<GetOrderDetailResponseModel>.ValidationError("Order ID must be positive.");
            }

            var headers = await _database.Database
                .SqlQuery<OrderDetailHeaderRecord>($"EXEC dbo.sp_GetOrderDetailHeaderById @OrderId = {orderId}")
                .ToListAsync(cancellationToken);

            var header = headers.FirstOrDefault();
            if (header is null)
            {
                return Result<GetOrderDetailResponseModel>.NotFoundError("Order was not found.");
            }

            var items = await _database.TblOrderItems
                .AsNoTracking()
                .Where(oi => oi.OrderId == orderId)
                .OrderBy(oi => oi.OrderItemId)
                .Select(oi => new OrderItemResponseModel
                {
                    OrderItemId = oi.OrderItemId,
                    VariantId = oi.VariantId,
                    ProductName = oi.ProductName,
                    ProductCode = oi.ProductCode,
                    Sku = oi.Sku,
                    SizeName = oi.SizeName,
                    ColorName = oi.ColorName,
                    UnitPrice = oi.UnitPrice,
                    Quantity = oi.Quantity,
                    Subtotal = oi.Subtotal ?? (oi.UnitPrice * oi.Quantity)
                })
                .ToListAsync(cancellationToken);

            var payment = await _database.TblPayments
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.OrderId == orderId, cancellationToken);

            return Result<GetOrderDetailResponseModel>.Success(new GetOrderDetailResponseModel
            {
                OrderId = header.OrderId,
                OrderNumber = header.OrderNumber,
                UserId = header.UserId,
                CustomerName = header.CustomerName,
                CustomerEmail = header.CustomerEmail,
                CustomerPhone = header.CustomerPhone,
                AddressId = header.AddressId,
                ShippingRecipientName = header.ShippingRecipientName,
                ShippingPhoneNumber = header.ShippingPhoneNumber,
                ShippingAddress = header.ShippingAddress,
                TotalAmount = header.TotalAmount,
                OrderStatus = header.OrderStatus,
                OrderSource = header.OrderSource,
                Notes = header.Notes,
                CancelReason = header.CancelReason,
                CancelledAt = header.CancelledAt,
                CancelledByName = header.CancelledByName,
                CreatedAt = header.CreatedAt,
                UpdatedAt = header.UpdatedAt,
                PaymentMethod = header.PaymentMethod,
                PaymentStatus = header.PaymentStatus,
                TransactionReference = payment?.TransactionReference,
                ScreenshotUrl = payment?.ScreenshotUrl,
                Items = items
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetDetailAsync => Failed loading order detail. OrderId={OrderId}", orderId);
            return Result<GetOrderDetailResponseModel>.SystemError("Could not load order details.");
        }
    }

    public async Task<Result<GetOrderCustomersResponseModel>> GetCustomersAsync(
        GetOrderCustomersRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _database.TblUsers
                .AsNoTracking()
                .Where(u => !u.IsDeleted && u.IsActive);

            if (!string.IsNullOrWhiteSpace(request?.SearchTerm))
            {
                var term = request.SearchTerm.Trim();
                query = query.Where(u =>
                    u.FullName.Contains(term)
                    || u.Email.Contains(term)
                    || (u.Phone != null && u.Phone.Contains(term)));
            }

            var customers = await query
                .OrderBy(u => u.FullName)
                .Take(30)
                .Select(u => new OrderCustomerOptionModel
                {
                    UserId = u.UserId,
                    FullName = u.FullName,
                    Email = u.Email,
                    Phone = u.Phone
                })
                .ToListAsync(cancellationToken);

            return Result<GetOrderCustomersResponseModel>.Success(new GetOrderCustomersResponseModel
            {
                Customers = customers
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetCustomersAsync => Failed loading customers.");
            return Result<GetOrderCustomersResponseModel>.SystemError("Could not load customer list.");
        }
    }

    public async Task<Result<GetOrderableVariantsResponseModel>> GetOrderableVariantsAsync(
        GetOrderableVariantsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var searchTerm = string.IsNullOrWhiteSpace(request?.SearchTerm) ? null : request.SearchTerm.Trim();
            var variants = await _database.Database
                .SqlQuery<OrderableVariantModel>($"EXEC dbo.sp_GetOrderableVariants @SearchTerm = {searchTerm}")
                .ToListAsync(cancellationToken);

            return Result<GetOrderableVariantsResponseModel>.Success(new GetOrderableVariantsResponseModel
            {
                Variants = variants
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetOrderableVariantsAsync => Failed loading variants.");
            return Result<GetOrderableVariantsResponseModel>.SystemError("Could not load available variants.");
        }
    }

    public async Task<Result<CreateOrderResponseModel>> CreatePhoneOrderAsync(
        AdminCreatePhoneOrderRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateCreatePhoneOrder(request);
            if (!validation.IsSuccess)
            {
                return Result<CreateOrderResponseModel>.ValidationError(validation.Message);
            }

            int customerUserId;
            if (request.ExistingUserId.HasValue && request.ExistingUserId.Value > 0)
            {
                var existingUser = await _database.TblUsers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => u.UserId == request.ExistingUserId.Value && !u.IsDeleted, cancellationToken);

                if (existingUser is null)
                {
                    return Result<CreateOrderResponseModel>.NotFoundError("Selected customer account was not found.");
                }

                customerUserId = existingUser.UserId;
            }
            else
            {
                var phone = request.ShippingPhoneNumber.Trim();
                var email = string.IsNullOrWhiteSpace(request.CustomerEmail)
                    ? $"phone.{phone}@customer.everyday.local"
                    : request.CustomerEmail.Trim();

                var existingByEmail = await _database.TblUsers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(u => !u.IsDeleted && u.Email == email, cancellationToken);

                if (existingByEmail is not null)
                {
                    customerUserId = existingByEmail.UserId;
                }
                else
                {
                    var newCustomer = new TblUser
                    {
                        FullName = request.ShippingRecipientName.Trim(),
                        Email = email,
                        Phone = phone,
                        Role = "Customer",
                        IsActive = true,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow
                    };
                    newCustomer.PasswordHash = UserPasswordHasher.HashPassword(newCustomer, Guid.NewGuid().ToString("N"));
                    _database.TblUsers.Add(newCustomer);
                    await _database.SaveChangesAsync(cancellationToken);
                    customerUserId = newCustomer.UserId;
                }
            }

            var reservationResult = await _orderStockService.CreateOrderWithReservationAsync(
                new CreateOrderRequestModel
                {
                    UserId = customerUserId,
                    ShippingRecipientName = request.ShippingRecipientName.Trim(),
                    ShippingPhoneNumber = request.ShippingPhoneNumber.Trim(),
                    ShippingAddress = request.ShippingAddress.Trim(),
                    Items = request.Items
                },
                cancellationToken);

            if (!reservationResult.IsSuccess || reservationResult.Data is null)
            {
                return reservationResult;
            }

            var orderEntity = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == reservationResult.Data.OrderId, cancellationToken);

            if (orderEntity is not null)
            {
                orderEntity.OrderSource = "Phone";
                orderEntity.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
                orderEntity.UpdatedAt = DateTime.UtcNow;

                var normalizedMethod = request.PaymentMethod.Trim().ToUpperInvariant();
                _database.TblPayments.Add(new TblPayment
                {
                    OrderId = orderEntity.OrderId,
                    PaymentMethod = normalizedMethod,
                    Amount = orderEntity.TotalAmount > 0 ? orderEntity.TotalAmount : 1m,
                    PaymentStatus = "Pending",
                    CreatedAt = DateTime.UtcNow
                });

                await _database.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "[Admin_Domain] CreatePhoneOrderAsync => Phone order created. OrderNumber={OrderNumber}, ActingUserId={ActingUserId}",
                reservationResult.Data.OrderNumber,
                actingUserId);

            return Result<CreateOrderResponseModel>.Success(
                reservationResult.Data,
                $"Phone order {reservationResult.Data.OrderNumber} created and stock reserved.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] CreatePhoneOrderAsync => Failed creating phone order.");
            return Result<CreateOrderResponseModel>.SystemError("Could not create phone order. Please try again.");
        }
    }

    public async Task<Result<UpdateOrderStatusResponseModel>> UpdateStatusAsync(
        UpdateOrderStatusRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateStatusUpdate(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateOrderStatusResponseModel>.ValidationError(validation.Message);
            }

            var order = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == request.OrderId, cancellationToken);

            if (order is null)
            {
                return Result<UpdateOrderStatusResponseModel>.NotFoundError("Order was not found.");
            }

            if (string.Equals(order.OrderStatus, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                return Result<UpdateOrderStatusResponseModel>.ValidationError("Cancelled orders cannot be updated.");
            }

            if (string.Equals(order.OrderStatus, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase))
            {
                return Result<UpdateOrderStatusResponseModel>.ValidationError("Delivered orders are already completed.");
            }

            var targetStatus = OrderStatuses.UpdatableTargets.First(s =>
                string.Equals(s, request.NewStatus.Trim(), StringComparison.OrdinalIgnoreCase));

            var previousStatus = order.OrderStatus;

            // Moving out of Pending into delivery/fulfillment finalizes stock deduction idempotently.
            if (!string.Equals(targetStatus, OrderStatuses.Pending, StringComparison.OrdinalIgnoreCase))
            {
                var stockResult = await _orderStockService.FinalizeStockDeductionAsync(order.OrderId, actingUserId, cancellationToken);
                if (!stockResult.IsSuccess)
                {
                    return Result<UpdateOrderStatusResponseModel>.ValidationError(stockResult.Message);
                }

                // Refresh tracked order after FinalizeStockDeductionAsync
                await _database.Entry(order).ReloadAsync(cancellationToken);
            }

            var nowUtc = DateTime.UtcNow;
            order.OrderStatus = targetStatus;
            order.UpdatedAt = nowUtc;

            if (string.Equals(targetStatus, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase))
            {
                var pendingPayment = await _database.TblPayments
                    .FirstOrDefaultAsync(
                        p => p.OrderId == order.OrderId && (p.PaymentStatus == "Pending" || p.PaymentStatus == "Submitted"),
                        cancellationToken);

                if (pendingPayment is not null)
                {
                    pendingPayment.PaymentStatus = "Paid";
                    pendingPayment.PaidAt = nowUtc;
                    pendingPayment.VerifiedBy = actingUserId > 0 ? actingUserId : null;
                    pendingPayment.VerifiedAt = nowUtc;
                    pendingPayment.UpdatedAt = nowUtc;
                }
            }

            await _database.SaveChangesAsync(cancellationToken);

            if (string.Equals(targetStatus, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase))
            {
                await AwardLoyaltyPointsForDeliveredOrderAsync(order, cancellationToken);
            }

            await NotifyCustomerOrderStatusChangedAsync(order, targetStatus, cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateStatusAsync => Order status updated. OrderId={OrderId}, From={From}, To={To}",
                order.OrderId,
                previousStatus,
                targetStatus);

            return Result<UpdateOrderStatusResponseModel>.Success(
                new UpdateOrderStatusResponseModel
                {
                    OrderId = order.OrderId,
                    OrderNumber = order.OrderNumber,
                    PreviousStatus = previousStatus,
                    OrderStatus = targetStatus,
                    UpdatedAt = nowUtc
                },
                $"Order {order.OrderNumber} updated to {targetStatus}.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] UpdateStatusAsync => Failed updating order status. OrderId={OrderId}", request?.OrderId ?? 0);
            return Result<UpdateOrderStatusResponseModel>.SystemError("Could not update order status.");
        }
    }

    private async Task AwardLoyaltyPointsForDeliveredOrderAsync(
        TblOrder order,
        CancellationToken cancellationToken)
    {
        if (!await _loyaltyPointService.IsLoyaltyEnabledAsync(cancellationToken))
        {
            _logger.LogInformation(
                "[Admin_Domain] AwardLoyaltyPointsForDeliveredOrderAsync => Loyalty system is disabled. Skipping award. OrderId={OrderId}",
                order.OrderId);
            return;
        }

        var customer = await _database.TblUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == order.UserId, cancellationToken);

        var previousDeliveredOrder = await _database.TblOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(
                o => o.UserId == order.UserId
                     && o.OrderId != order.OrderId
                     && o.OrderStatus == OrderStatuses.Delivered,
                cancellationToken);

        var isFirstPurchase = previousDeliveredOrder is null;
        var eventKey = _loyaltyPointService.ResolveEventKey(isFirstPurchase, order.TotalAmount);
        if (string.IsNullOrWhiteSpace(eventKey))
        {
            _logger.LogInformation(
                "[Admin_Domain] AwardLoyaltyPointsForDeliveredOrderAsync => Order does not meet loyalty rule threshold. Skipping award. OrderId={OrderId}, TotalAmount={TotalAmount}, IsFirstPurchase={IsFirstPurchase}",
                order.OrderId,
                order.TotalAmount,
                isFirstPurchase);
            return;
        }

        var loyaltyRequest = new AwardLoyaltyPointsRequestModel
        {
            EventKey = eventKey,
            ExternalUserId = order.UserId.ToString(),
            CustomerAmount = order.TotalAmount,
            ReferenceId = order.OrderNumber,
            FullName = customer?.FullName ?? order.ShippingRecipientName,
            Email = customer?.Email,
            Mobile = !string.IsNullOrWhiteSpace(customer?.Phone) ? customer.Phone : order.ShippingPhoneNumber,
            Description = isFirstPurchase
                ? $"First-time order {order.OrderNumber} delivered"
                : $"Order {order.OrderNumber} delivered"
        };

        var loyaltyResult = await _loyaltyPointService.AwardPointsAsync(loyaltyRequest, cancellationToken);
        if (!loyaltyResult.IsSuccess)
        {
            _logger.LogWarning(
                "[Admin_Domain] AwardLoyaltyPointsForDeliveredOrderAsync => Order delivered, but awarding loyalty points failed. OrderId={OrderId}, EventKey={EventKey}, IsFirstPurchase={IsFirstPurchase}, Message={Message}",
                order.OrderId,
                eventKey,
                isFirstPurchase,
                loyaltyResult.Message);
            return;
        }

        _logger.LogInformation(
            "[Admin_Domain] AwardLoyaltyPointsForDeliveredOrderAsync => Loyalty points awarded for delivered order. OrderId={OrderId}, EventKey={EventKey}, IsFirstPurchase={IsFirstPurchase}, CurrentBalance={CurrentBalance}",
            order.OrderId,
            eventKey,
            isFirstPurchase,
            loyaltyResult.Data?.CurrentBalance);
    }

    public async Task<Result<CancelOrderResponseModel>> CancelOrderAsync(
        CancelOrderRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateCancelOrder(request);
            if (!validation.IsSuccess)
            {
                return Result<CancelOrderResponseModel>.ValidationError(validation.Message);
            }

            var order = await _database.TblOrders
                .FirstOrDefaultAsync(o => o.OrderId == request.OrderId, cancellationToken);

            if (order is null)
            {
                return Result<CancelOrderResponseModel>.NotFoundError("Order was not found.");
            }

            if (string.Equals(order.OrderStatus, OrderStatuses.Delivered, StringComparison.OrdinalIgnoreCase))
            {
                return Result<CancelOrderResponseModel>.ValidationError("Delivered orders cannot be cancelled.");
            }

            if (string.Equals(order.OrderStatus, OrderStatuses.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                return Result<CancelOrderResponseModel>.ValidationError("This order is already cancelled.");
            }

            var cleanReason = request.CancelReason.Trim();
            var stockRelease = await _orderStockService.ReleaseOrRestockOrderAsync(
                order.OrderId,
                cleanReason,
                actingUserId,
                cancellationToken);

            if (!stockRelease.IsSuccess)
            {
                return Result<CancelOrderResponseModel>.ValidationError(stockRelease.Message);
            }

            await _database.Entry(order).ReloadAsync(cancellationToken);

            var nowUtc = DateTime.UtcNow;
            order.CancelReason = cleanReason;
            order.CancelledAt = nowUtc;
            order.CancelledBy = actingUserId > 0 ? actingUserId : null;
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

            await _database.SaveChangesAsync(cancellationToken);

            var customerNotice =
                $"Dear {order.ShippingRecipientName}, your EVERYDAY order {order.OrderNumber} has been cancelled. Reason: {cleanReason}. Please contact us if you need assistance.";

            await NotifyCustomerOrderCancelledAsync(order, cleanReason, cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] CancelOrderAsync => Order cancelled. OrderId={OrderId}, OrderNumber={OrderNumber}",
                order.OrderId,
                order.OrderNumber);

            return Result<CancelOrderResponseModel>.Success(
                new CancelOrderResponseModel
                {
                    OrderId = order.OrderId,
                    OrderNumber = order.OrderNumber,
                    OrderStatus = OrderStatuses.Cancelled,
                    CancelReason = cleanReason,
                    CancelledAt = nowUtc,
                    CustomerNoticeMessage = customerNotice
                },
                $"Order {order.OrderNumber} cancelled and stock released.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] CancelOrderAsync => Failed cancelling order. OrderId={OrderId}", request?.OrderId ?? 0);
            return Result<CancelOrderResponseModel>.SystemError("Could not cancel order.");
        }
    }

    private async Task NotifyCustomerOrderStatusChangedAsync(
        TblOrder order,
        string newStatus,
        CancellationToken cancellationToken)
    {
        try
        {
            var (title, body) = newStatus switch
            {
                OrderStatuses.Confirmed => (
                    "Order Confirmed",
                    $"Your TeeLove order {order.OrderNumber} has been confirmed and is being prepared."),
                OrderStatuses.Processing => (
                    "Order Processing",
                    $"We are packing your TeeLove order {order.OrderNumber}."),
                OrderStatuses.Shipped => (
                    "Order Shipped",
                    $"Great news! Your TeeLove order {order.OrderNumber} is on its way."),
                OrderStatuses.Delivered => (
                    "Order Delivered",
                    $"Your TeeLove order {order.OrderNumber} has been delivered. Enjoy your new tees!"),
                _ => (
                    "Order Update",
                    $"Your TeeLove order {order.OrderNumber} status is now {newStatus}.")
            };

            var notifyResult = await _notificationService.SendToUserAsync(
                new SendNotificationToUserRequestModel
                {
                    UserId = order.UserId,
                    Title = title,
                    Body = body,
                    Data = new Dictionary<string, string>
                    {
                        ["route"] = $"/orders/{order.OrderId}",
                        ["orderId"] = order.OrderId.ToString(),
                        ["orderNumber"] = order.OrderNumber,
                        ["status"] = newStatus
                    }
                },
                cancellationToken);

            if (!notifyResult.IsSuccess)
            {
                _logger.LogInformation(
                    "[Admin_Domain] NotifyCustomerOrderStatusChangedAsync => Push notification skipped or not delivered. OrderId={OrderId}, Message={Message}",
                    order.OrderId,
                    notifyResult.Message);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Domain] NotifyCustomerOrderStatusChangedAsync => Non-fatal push notification failure. OrderId={OrderId}",
                order.OrderId);
        }
    }

    private async Task NotifyCustomerOrderCancelledAsync(
        TblOrder order,
        string reason,
        CancellationToken cancellationToken)
    {
        try
        {
            var notifyResult = await _notificationService.SendToUserAsync(
                new SendNotificationToUserRequestModel
                {
                    UserId = order.UserId,
                    Title = "Order Cancelled",
                    Body = $"Your TeeLove order {order.OrderNumber} has been cancelled. Reason: {reason}",
                    Data = new Dictionary<string, string>
                    {
                        ["route"] = $"/orders/{order.OrderId}",
                        ["orderId"] = order.OrderId.ToString(),
                        ["orderNumber"] = order.OrderNumber,
                        ["status"] = OrderStatuses.Cancelled
                    }
                },
                cancellationToken);

            if (!notifyResult.IsSuccess)
            {
                _logger.LogInformation(
                    "[Admin_Domain] NotifyCustomerOrderCancelledAsync => Push notification skipped or not delivered. OrderId={OrderId}, Message={Message}",
                    order.OrderId,
                    notifyResult.Message);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "[Admin_Domain] NotifyCustomerOrderCancelledAsync => Non-fatal push notification failure. OrderId={OrderId}",
                order.OrderId);
        }
    }

    private sealed class OrderListRecord
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string ShippingRecipientName { get; set; } = string.Empty;
        public string ShippingPhoneNumber { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
        public string OrderSource { get; set; } = "Online";
        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancelledByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int TotalItems { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }
        public int TotalCount { get; set; }
    }

    private sealed class OrderDetailHeaderRecord
    {
        public int OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        public int? AddressId { get; set; }
        public string ShippingRecipientName { get; set; } = string.Empty;
        public string ShippingPhoneNumber { get; set; } = string.Empty;
        public string ShippingAddress { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public string OrderStatus { get; set; } = string.Empty;
        public string OrderSource { get; set; } = "Online";
        public string? Notes { get; set; }
        public string? CancelReason { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancelledByName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }
    }
}
