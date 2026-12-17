using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.Colors;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Color;

public sealed partial class ColorValidationPolicy
{
    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}$")]
    private static partial Regex HexColorPattern();

    [GeneratedRegex(@"^[A-Za-z0-9\s.'-]+$")]
    private static partial Regex AllowedColorNamePattern();

    public Result<bool> ValidateCreate(CreateColorRequestModel? request)
    {
        if (request is null)
        {
            return Result<bool>.ValidationError("Color details were not provided.");
        }

        var colorName = request.ColorName?.Trim();
        if (string.IsNullOrWhiteSpace(colorName) || !AllowedColorNamePattern().IsMatch(colorName))
        {
            return Result<bool>.ValidationError("Color name is required and must use English letters or numbers.");
        }

        if (!string.IsNullOrWhiteSpace(request.ColorCode) && !HexColorPattern().IsMatch(request.ColorCode.Trim()))
        {
            return Result<bool>.ValidationError("Color hex code must be in #RRGGBB format (e.g. #292A26).");
        }

        return Result<bool>.Success(true);
    }

    public static string NormalizeColorCode(string? colorCode)
    {
        return string.IsNullOrWhiteSpace(colorCode)
            ? "#292A26"
            : colorCode.Trim().ToUpperInvariant();
    }
}
