namespace Customer_Model.Features.Cart;

public sealed class GetCartRequestModel
{
}

public sealed class GetCartResponseModel
{
    public int CartId { get; set; }

    public IReadOnlyList<CustomerCartItemModel> Items { get; set; } = Array.Empty<CustomerCartItemModel>();

    public decimal Subtotal { get; set; }

    public int TotalItems { get; set; }
}

public sealed class CustomerCartItemModel
{
    public int CartItemId { get; set; }

    public int ProductId { get; set; }

    public int VariantId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string ColorName { get; set; } = string.Empty;

    public string? ColorCode { get; set; }

    public string SizeName { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public int AvailableStock { get; set; }

    public decimal Subtotal { get; set; }
}

public sealed class AddToCartRequestModel
{
    public int VariantId { get; set; }

    public int Quantity { get; set; } = 1;
}

public sealed class AddToCartResponseModel
{
    public int CartItemId { get; set; }

    public int TotalItems { get; set; }
}

public sealed class UpdateCartItemRequestModel
{
    public int CartItemId { get; set; }

    public int Quantity { get; set; }
}

public sealed class UpdateCartItemResponseModel
{
    public int CartItemId { get; set; }

    public int Quantity { get; set; }

    public decimal Subtotal { get; set; }
}

public sealed class RemoveCartItemRequestModel
{
    public int CartItemId { get; set; }
}

public sealed class RemoveCartItemResponseModel
{
    public bool IsRemoved { get; set; }
}
