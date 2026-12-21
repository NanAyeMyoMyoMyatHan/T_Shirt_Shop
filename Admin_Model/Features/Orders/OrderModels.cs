using T_Shirt_Shop_Shared;

namespace Admin_Model.Features.Orders;

public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        Pending, Confirmed, Processing, Shipped, Delivered, Cancelled
    });

    public static IReadOnlyList<string> UpdatableTargets { get; } = Array.AsReadOnly(new[]
    {
        Pending, Confirmed, Processing, Shipped, Delivered
    });
}

public static class OrderStatusFilters
{
    public const string All = "All";
    public const string Pending = "Pending";
    public const string ToDeliver = "ToDeliver";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";
}

public sealed class CreateOrderRequestModel
{
    public int UserId { get; set; }
    public int? AddressId { get; set; }
    public string ShippingRecipientName { get; set; } = string.Empty;
    public string ShippingPhoneNumber { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public IReadOnlyList<CreateOrderItemRequestModel> Items { get; set; } = Array.Empty<CreateOrderItemRequestModel>();
}

public sealed class AdminCreatePhoneOrderRequestModel
{
    public int? ExistingUserId { get; set; }
    public string? CustomerEmail { get; set; }
    public string ShippingRecipientName { get; set; } = string.Empty;
    public string ShippingPhoneNumber { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = "COD";
    public string? Notes { get; set; }
    public IReadOnlyList<CreateOrderItemRequestModel> Items { get; set; } = Array.Empty<CreateOrderItemRequestModel>();
}

public sealed class CreateOrderItemRequestModel
{
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}

public sealed class GetOrderRequestModel
{
    public int OrderId { get; set; }
}

public sealed class GetOrderSummaryRequestModel
{
}

public sealed class GetOrderSummaryResponseModel
{
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public int InDeliveryOrders { get; set; }
    public int DeliveredOrders { get; set; }
    public int CancelledOrders { get; set; }
}

public sealed class GetOrdersPagedListRequestModel
{
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = OrderStatusFilters.All;
}

public sealed class OrderListItemModel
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
}

public sealed class GetOrdersPagedListResponseModel
{
    public IReadOnlyList<OrderListItemModel> Items { get; set; } = Array.Empty<OrderListItemModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}

public sealed class GetOrderDetailResponseModel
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
    public string? TransactionReference { get; set; }
    public string? ScreenshotUrl { get; set; }
    public IReadOnlyList<OrderItemResponseModel> Items { get; set; } = Array.Empty<OrderItemResponseModel>();
}

public sealed class UpdateOrderStatusRequestModel
{
    public int OrderId { get; set; }
    public string NewStatus { get; set; } = string.Empty;
}

public sealed class UpdateOrderStatusResponseModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public sealed class CancelOrderRequestModel
{
    public int OrderId { get; set; }
    public string CancelReason { get; set; } = string.Empty;
}

public sealed class CancelOrderResponseModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string OrderStatus { get; set; } = OrderStatuses.Cancelled;
    public string CancelReason { get; set; } = string.Empty;
    public DateTime CancelledAt { get; set; }
    public string CustomerNoticeMessage { get; set; } = string.Empty;
}

public sealed class GetOrderCustomersRequestModel
{
    public string? SearchTerm { get; set; }
}

public sealed class OrderCustomerOptionModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
}

public sealed class GetOrderCustomersResponseModel
{
    public IReadOnlyList<OrderCustomerOptionModel> Customers { get; set; } = Array.Empty<OrderCustomerOptionModel>();
}

public sealed class GetOrderableVariantsRequestModel
{
    public string? SearchTerm { get; set; }
}

public sealed class OrderableVariantModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
}

public sealed class GetOrderableVariantsResponseModel
{
    public IReadOnlyList<OrderableVariantModel> Variants { get; set; } = Array.Empty<OrderableVariantModel>();
}

public class OrderResponseModel
{
    public int OrderId { get; set; }
    public int UserId { get; set; }
    public int? AddressId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string ShippingRecipientName { get; set; } = string.Empty;
    public string ShippingPhoneNumber { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<OrderItemResponseModel> Items { get; set; } = Array.Empty<OrderItemResponseModel>();
}

public sealed class CreateOrderResponseModel : OrderResponseModel { }
public sealed class GetOrderResponseModel : OrderResponseModel { }

public sealed class OrderItemResponseModel
{
    public int OrderItemId { get; set; }
    public int VariantId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string? Sku { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal? Subtotal { get; set; }
}
