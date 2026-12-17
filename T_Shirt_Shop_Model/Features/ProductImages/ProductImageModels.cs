namespace T_Shirt_Shop_Model.Features.ProductImages;

public sealed class CreateProductImageRequestModel
{
    public int ProductId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class UpdateProductImageRequestModel
{
    public int ImageId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class GetProductImageRequestModel
{
    public int ImageId { get; set; }
}

public sealed class DeleteProductImageRequestModel
{
    public int ImageId { get; set; }
}

public sealed class UploadProductImageResponseModel
{
    public string ImageUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}

public class ProductImageResponseModel
{
    public int ImageId { get; set; }
    public int ProductId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public sealed class CreateProductImageResponseModel : ProductImageResponseModel { }
public sealed class GetProductImageResponseModel : ProductImageResponseModel { }
public sealed class UpdateProductImageResponseModel : ProductImageResponseModel { }

public sealed class DeleteProductImageResponseModel
{
    public int ImageId { get; set; }
    public bool IsDeleted { get; set; }
}
