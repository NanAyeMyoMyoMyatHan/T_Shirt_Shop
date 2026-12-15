namespace T_Shirt_Shop_Model.Features.ProductVariants;

public sealed class CreateProductVariantRequestModel
{
    public int ProductId { get; set; }
    public int ColorId { get; set; }
    public int SizeId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}

public sealed class UpdateProductVariantRequestModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public int ColorId { get; set; }
    public int SizeId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}

public sealed class GetProductVariantRequestModel
{
    public int VariantId { get; set; }
}

public class ProductVariantResponseModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public int ColorId { get; set; }
    public int SizeId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}

public sealed class CreateProductVariantResponseModel : ProductVariantResponseModel { }
public sealed class GetProductVariantResponseModel : ProductVariantResponseModel { }
public sealed class UpdateProductVariantResponseModel : ProductVariantResponseModel { }


