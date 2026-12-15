using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Model.Features.Products;

public sealed class GetProductsPagedListRequestModel
{
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
    public string? SearchTerm { get; set; }
    public decimal? MinimumPrice { get; set; }
    public decimal? MaximumPrice { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateProductRequestModel
{
    public string ProductName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class UpdateProductRequestModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
}

public sealed class GetProductRequestModel
{
    public int ProductId { get; set; }
}

public class ProductResponseModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class CreateProductResponseModel : ProductResponseModel { }
public sealed class GetProductResponseModel : ProductResponseModel { }
public sealed class UpdateProductResponseModel : ProductResponseModel { }

public sealed class GetProductsPagedListResponseModel
{
    public IReadOnlyList<ProductResponseModel> Items { get; set; } = Array.Empty<ProductResponseModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}


