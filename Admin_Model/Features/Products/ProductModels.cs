using Admin_Model.Features.ProductImages;
using Admin_Model.Features.ProductVariants;
using T_Shirt_Shop_Shared;

namespace Admin_Model.Features.Products;

public static class ProductStatusFilters
{
    public const string All = "All";
    public const string Active = "Active";
    public const string Inactive = "Inactive";
    public const string Archived = "Archived";
    public const string LowStock = "LowStock";
    public const string OutOfStock = "OutOfStock";
}

public sealed class GetProductsPagedListRequestModel
{
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = ProductStatusFilters.All;
}

public sealed class GetProductListSummaryRequestModel
{
}

public sealed class GetProductListSummaryResponseModel
{
    public int TotalProducts { get; set; }
    public int ActiveProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int ArchivedProducts { get; set; }
    public int LowStockThreshold { get; set; } = 5;
}

public sealed class CreateProductImageInputModel
{
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class CreateProductVariantInputModel
{
    public int ColorId { get; set; }
    public int SizeId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
}

public sealed class GetProductCategoriesRequestModel
{
}

public sealed class ProductCategoryOptionModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public sealed class GetProductCategoriesResponseModel
{
    public IReadOnlyList<ProductCategoryOptionModel> Categories { get; set; } = Array.Empty<ProductCategoryOptionModel>();
}

public sealed class CreateProductRequestModel
{
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; } = true;
    public IReadOnlyList<CreateProductImageInputModel> Images { get; set; } = Array.Empty<CreateProductImageInputModel>();
    public IReadOnlyList<CreateProductVariantInputModel> Variants { get; set; } = Array.Empty<CreateProductVariantInputModel>();
}

public sealed class UpdateProductRequestModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
    public int? CategoryId { get; set; }
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<CreateProductImageInputModel>? Images { get; set; }
}

public sealed class GetProductRequestModel
{
    public int ProductId { get; set; }
}

public sealed class ArchiveProductRequestModel
{
    public int ProductId { get; set; }
}

public sealed class RestoreProductRequestModel
{
    public int ProductId { get; set; }
}

public sealed class DeleteProductRequestModel
{
    public int ProductId { get; set; }
}

public sealed class CheckProductNameWarningRequestModel
{
    public string ProductName { get; set; } = string.Empty;
    public int? ExcludeProductId { get; set; }
}

public sealed class SimilarProductMatchModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
}

public sealed class CheckProductNameWarningResponseModel
{
    public bool HasSimilarProducts { get; set; }
    public string? WarningMessage { get; set; }
    public IReadOnlyList<SimilarProductMatchModel> Matches { get; set; } = Array.Empty<SimilarProductMatchModel>();
}

public class ProductResponseModel
{
    public int ProductId { get; set; }
    public int? CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public bool IsArchived { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class ProductListItemModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public int VariantCount { get; set; }
    public int TotalStock { get; set; }
    public int TotalReserved { get; set; }
    public int AvailableStock => Math.Max(0, TotalStock - TotalReserved);
    public decimal? MinVariantPrice { get; set; }
    public decimal? MaxVariantPrice { get; set; }
    public bool HasOrderHistory { get; set; }
}

public sealed class ProductOrderHistoryItemModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public int OrderItemId { get; set; }
    public int VariantId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public string SizeName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
}

public sealed class GetProductDetailResponseModel
{
    public ProductResponseModel Product { get; set; } = new();
    public IReadOnlyList<ProductImageResponseModel> Images { get; set; } = Array.Empty<ProductImageResponseModel>();
    public IReadOnlyList<ProductVariantDetailModel> Variants { get; set; } = Array.Empty<ProductVariantDetailModel>();
    public IReadOnlyList<ProductOrderHistoryItemModel> OrderHistory { get; set; } = Array.Empty<ProductOrderHistoryItemModel>();
    public bool HasOrderHistory { get; set; }
    public int TotalStock { get; set; }
    public int TotalReserved { get; set; }
    public int AvailableStock => Math.Max(0, TotalStock - TotalReserved);
}

public sealed class CreateProductResponseModel : ProductResponseModel
{
    public int? ExistingProductIdWithSameCode { get; set; }
}

public sealed class GetProductResponseModel : ProductResponseModel { }
public sealed class UpdateProductResponseModel : ProductResponseModel { }

public sealed class ArchiveProductResponseModel
{
    public int ProductId { get; set; }
    public bool IsArchived { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ArchivedAt { get; set; }
}

public sealed class DeleteProductResponseModel
{
    public int ProductId { get; set; }
    public bool IsDeleted { get; set; }
}

public sealed class GetProductsPagedListResponseModel
{
    public IReadOnlyList<ProductListItemModel> Items { get; set; } = Array.Empty<ProductListItemModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}
