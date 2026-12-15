namespace T_Shirt_Shop_Model.Features.Carts;

public sealed class CreateCartRequestModel
{
    public int UserId { get; set; }
}

public sealed class GetCartRequestModel
{
    public int UserId { get; set; }
}

public class CartResponseModel
{
    public int CartId { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public IReadOnlyList<CartItemResponseModel> Items { get; set; } = Array.Empty<CartItemResponseModel>();
}

public sealed class CreateCartResponseModel : CartResponseModel { }
public sealed class GetCartResponseModel : CartResponseModel { }

public sealed class AddCartItemRequestModel
{
    public int CartId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}

public sealed class UpdateCartItemRequestModel
{
    public int CartItemId { get; set; }
    public int Quantity { get; set; }
}

public class CartItemResponseModel
{
    public int CartItemId { get; set; }
    public int VariantId { get; set; }
    public int Quantity { get; set; }
}

public sealed class AddCartItemResponseModel : CartItemResponseModel { }
public sealed class UpdateCartItemResponseModel : CartItemResponseModel { }


