namespace T_Shirt_Shop_Model.Features.Colors;

public sealed class GetColorsRequestModel
{
}

public sealed class CreateColorRequestModel
{
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
}

public sealed class BulkCreateColorsRequestModel
{
    public IReadOnlyList<CreateColorRequestModel> Colors { get; set; } = Array.Empty<CreateColorRequestModel>();
}

public sealed class UpdateColorRequestModel
{
    public int ColorId { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
}

public sealed class GetColorRequestModel
{
    public int ColorId { get; set; }
}

public class ColorResponseModel
{
    public int ColorId { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class GetColorsResponseModel
{
    public IReadOnlyList<ColorResponseModel> Colors { get; set; } = Array.Empty<ColorResponseModel>();
}

public sealed class CreateColorResponseModel : ColorResponseModel { }
public sealed class GetColorResponseModel : ColorResponseModel { }
public sealed class UpdateColorResponseModel : ColorResponseModel { }

public sealed class BulkCreateColorsResponseModel
{
    public int CreatedCount { get; set; }
    public IReadOnlyList<ColorResponseModel> Colors { get; set; } = Array.Empty<ColorResponseModel>();
}
