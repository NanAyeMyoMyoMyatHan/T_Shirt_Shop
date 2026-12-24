using T_Shirt_Shop_Shared;

namespace Customer_Model.Features.Catalog;

public sealed class GetCustomerProductsRequestModel
{
    public string? Search { get; set; }

    public int? CategoryId { get; set; }

    public int? ColorId { get; set; }

    public int? SizeId { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool? InStockOnly { get; set; }

    public string? SortBy { get; set; }

    public int PageNo { get; set; } = DevCode.DefaultPageNo;

    public int PageSize { get; set; } = DevCode.DefaultPageSize;
}

public sealed class GetCustomerProductsResponseModel
{
    public IReadOnlyList<CustomerProductSummaryModel> Products { get; set; } = Array.Empty<CustomerProductSummaryModel>();

    public IReadOnlyList<CustomerCategoryOptionModel> AvailableCategories { get; set; } = Array.Empty<CustomerCategoryOptionModel>();

    public IReadOnlyList<CustomerColorOptionModel> AvailableColors { get; set; } = Array.Empty<CustomerColorOptionModel>();

    public IReadOnlyList<CustomerSizeOptionModel> AvailableSizes { get; set; } = Array.Empty<CustomerSizeOptionModel>();

    public int TotalCount { get; set; }

    public int TotalCatalogCount { get; set; }

    public int PageNo { get; set; }

    public int PageSize { get; set; }
}

public sealed class CustomerProductSummaryModel
{
    public int ProductId { get; set; }

    public int? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? ProductCode { get; set; }

    public string? Description { get; set; }

    public decimal BasePrice { get; set; }

    public decimal MinPrice { get; set; }

    public decimal MaxPrice { get; set; }

    public string? PrimaryImageUrl { get; set; }

    public bool IsNewArrival { get; set; }

    public bool IsInStock { get; set; }

    public int TotalAvailableStock { get; set; }

    public int TotalSoldQuantity { get; set; }

    public IReadOnlyList<CustomerColorOptionModel> Colors { get; set; } = Array.Empty<CustomerColorOptionModel>();

    public IReadOnlyList<CustomerSizeOptionModel> Sizes { get; set; } = Array.Empty<CustomerSizeOptionModel>();
}

public sealed class GetCustomerProductDetailRequestModel
{
    public int ProductId { get; set; }
}

public sealed class GetCustomerProductDetailResponseModel
{
    public CustomerProductDetailModel Product { get; set; } = new();

    public IReadOnlyList<CustomerProductSummaryModel> RelatedProducts { get; set; } = Array.Empty<CustomerProductSummaryModel>();
}

public sealed class CustomerProductDetailModel
{
    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? ProductCode { get; set; }

    public string? Description { get; set; }

    public decimal BasePrice { get; set; }

    public IReadOnlyList<CustomerProductImageModel> Images { get; set; } = Array.Empty<CustomerProductImageModel>();

    public IReadOnlyList<CustomerProductVariantModel> Variants { get; set; } = Array.Empty<CustomerProductVariantModel>();

    public IReadOnlyList<CustomerColorOptionModel> Colors { get; set; } = Array.Empty<CustomerColorOptionModel>();

    public IReadOnlyList<CustomerSizeOptionModel> Sizes { get; set; } = Array.Empty<CustomerSizeOptionModel>();
}

public sealed class CustomerProductImageModel
{
    public int ImageId { get; set; }

    public string ImageUrl { get; set; } = string.Empty;

    public bool IsPrimary { get; set; }

    public int DisplayOrder { get; set; }
}

public sealed class CustomerProductVariantModel
{
    public int VariantId { get; set; }

    public int ColorId { get; set; }

    public string ColorName { get; set; } = string.Empty;

    public string? ColorCode { get; set; }

    public int SizeId { get; set; }

    public string SizeName { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int AvailableStock { get; set; }
}

public sealed class CustomerColorOptionModel
{
    public int ColorId { get; set; }

    public string ColorName { get; set; } = string.Empty;

    public string? ColorCode { get; set; }
}

public sealed class CustomerSizeOptionModel
{
    public int SizeId { get; set; }

    public string SizeName { get; set; } = string.Empty;
}

public sealed class CustomerCategoryOptionModel
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public int ProductCount { get; set; }
}

public sealed class GetBestSellingProductsRequestModel
{
    public int TopCount { get; set; } = 4;
}

public sealed class GetBestSellingProductsResponseModel
{
    public IReadOnlyList<CustomerProductSummaryModel> Products { get; set; } = Array.Empty<CustomerProductSummaryModel>();
}
