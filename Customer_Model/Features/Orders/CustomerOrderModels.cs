using T_Shirt_Shop_Shared;

namespace Customer_Model.Features.Orders;

public sealed class PlaceOrderRequestModel
{
    public int? AddressId { get; set; }

    public string RecipientName { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public string ShippingMethod { get; set; } = "Standard";

    public string PaymentMethod { get; set; } = "COD";

    public string? Notes { get; set; }

    public int PointsToRedeem { get; set; }

    public int? ClaimedRewardId { get; set; }

    public string? TransactionReference { get; set; }

    public string? ScreenshotUrl { get; set; }
}

public sealed class UploadPaymentProofResponseModel
{
    public string ScreenshotUrl { get; set; } = string.Empty;
}

public sealed class PlaceOrderResponseModel
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public decimal PointsDiscountAmount { get; set; }

    public decimal RewardDiscountAmount { get; set; }

    public string? AppliedRewardName { get; set; }

    public string OrderStatus { get; set; } = string.Empty;
}

public sealed class GetCustomerOrdersRequestModel
{
    public string? Status { get; set; }

    public int PageNo { get; set; } = DevCode.DefaultPageNo;

    public int PageSize { get; set; } = DevCode.DefaultPageSize;
}

public sealed class GetCustomerOrdersResponseModel
{
    public IReadOnlyList<CustomerOrderSummaryModel> Orders { get; set; } = Array.Empty<CustomerOrderSummaryModel>();

    public int TotalCount { get; set; }

    public int PageNo { get; set; }

    public int PageSize { get; set; }
}

public sealed class CustomerOrderSummaryModel
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public decimal TotalAmount { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public string PaymentMethod { get; set; } = string.Empty;

    public string PaymentStatus { get; set; } = string.Empty;

    public int ItemCount { get; set; }

    public string? FirstProductName { get; set; }

    public string? FirstProductImageUrl { get; set; }
}

public sealed class GetCustomerOrderDetailRequestModel
{
    public int OrderId { get; set; }
}

public sealed class GetCustomerOrderDetailResponseModel
{
    public CustomerOrderDetailModel Order { get; set; } = new();
}

public sealed class CustomerOrderDetailModel
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string OrderStatus { get; set; } = string.Empty;

    public string ShippingRecipientName { get; set; } = string.Empty;

    public string ShippingPhoneNumber { get; set; } = string.Empty;

    public string ShippingAddress { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public string? CancelReason { get; set; }

    public decimal TotalAmount { get; set; }

    public decimal EstimatedPointsEarned { get; set; }

    public IReadOnlyList<CustomerOrderItemModel> Items { get; set; } = Array.Empty<CustomerOrderItemModel>();

    public CustomerPaymentInfoModel? Payment { get; set; }
}

public sealed class CustomerOrderItemModel
{
    public int OrderItemId { get; set; }

    public int VariantId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string SizeName { get; set; } = string.Empty;

    public string ColorName { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal Subtotal { get; set; }
}

public sealed class CustomerPaymentInfoModel
{
    public string PaymentMethod { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string PaymentStatus { get; set; } = string.Empty;

    public string? TransactionReference { get; set; }

    public string? ScreenshotUrl { get; set; }

    public DateTime? PaidAt { get; set; }
}

public sealed class CancelCustomerOrderRequestModel
{
    public int OrderId { get; set; }

    public string CancelReason { get; set; } = string.Empty;
}

public sealed class CancelCustomerOrderResponseModel
{
    public int OrderId { get; set; }

    public string OrderNumber { get; set; } = string.Empty;

    public string OrderStatus { get; set; } = string.Empty;

    public string CancelReason { get; set; } = string.Empty;

    public DateTime CancelledAt { get; set; }
}
