namespace T_Shirt_Shop_Model.Features.Sizes;

public sealed class GetSizesRequestModel
{
}

public sealed class CreateSizeRequestModel
{
    public string SizeName { get; set; } = string.Empty;
}

public sealed class UpdateSizeRequestModel
{
    public int SizeId { get; set; }
    public string SizeName { get; set; } = string.Empty;
}

public sealed class GetSizeRequestModel
{
    public int SizeId { get; set; }
}

public class SizeResponseModel
{
    public int SizeId { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class GetSizesResponseModel
{
    public IReadOnlyList<SizeResponseModel> Sizes { get; set; } = Array.Empty<SizeResponseModel>();
}

public sealed class CreateSizeResponseModel : SizeResponseModel { }
public sealed class GetSizeResponseModel : SizeResponseModel { }
public sealed class UpdateSizeResponseModel : SizeResponseModel { }
