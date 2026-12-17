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

public sealed class BulkCreateProductVariantsRequestModel
{
    public int ProductId { get; set; }
    public IReadOnlyList<CreateProductVariantRequestModel> Variants { get; set; } = Array.Empty<CreateProductVariantRequestModel>();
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

public sealed class GetProductVariantsByProductRequestModel
{
    public int ProductId { get; set; }
}

public sealed class DeleteProductVariantRequestModel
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
    public int ReservedQuantity { get; set; }
}

public sealed class ProductVariantDetailModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public int ColorId { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
    public int SizeId { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool HasOrderHistory { get; set; }
    public bool HasCartReferences { get; set; }
}

public sealed class GetProductVariantsResponseModel
{
    public IReadOnlyList<ProductVariantDetailModel> Variants { get; set; } = Array.Empty<ProductVariantDetailModel>();
}

public sealed class CreateProductVariantResponseModel : ProductVariantResponseModel { }
public sealed class GetProductVariantResponseModel : ProductVariantResponseModel { }
public sealed class UpdateProductVariantResponseModel : ProductVariantResponseModel { }

public sealed class BulkCreateProductVariantsResponseModel
{
    public int ProductId { get; set; }
    public int CreatedCount { get; set; }
    public IReadOnlyList<ProductVariantDetailModel> CreatedVariants { get; set; } = Array.Empty<ProductVariantDetailModel>();
}

public sealed class DeleteProductVariantResponseModel
{
    public int VariantId { get; set; }
    public bool IsDeleted { get; set; }
}
