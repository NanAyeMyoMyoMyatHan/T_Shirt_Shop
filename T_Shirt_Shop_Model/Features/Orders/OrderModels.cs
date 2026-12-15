namespace T_Shirt_Shop_Model.Features.Orders;

public sealed class CreateOrderRequestModel
{
    public int UserId { get; set; }
    public int? AddressId { get; set; }
    public string ShippingRecipientName { get; set; } = string.Empty;
    public string ShippingPhoneNumber { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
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
    public string SizeName { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal? Subtotal { get; set; }
}


