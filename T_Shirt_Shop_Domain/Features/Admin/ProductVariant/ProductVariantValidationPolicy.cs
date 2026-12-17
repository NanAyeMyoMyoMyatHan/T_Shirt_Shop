using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.ProductVariants;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.ProductVariant;

public sealed partial class ProductVariantValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._-]+$")]
    private static partial Regex AllowedSkuPattern();

    public Result<bool> ValidateCreate(CreateProductVariantRequestModel? request)
    {
        if (request is null)
        {
            return Result<bool>.ValidationError("Variant details were not provided.");
        }

        if (request.ProductId <= 0 || request.ColorId <= 0 || request.SizeId <= 0)
        {
            return Result<bool>.ValidationError("Product, color, and size are required.");
        }

        var sku = request.Sku?.Trim();
        if (string.IsNullOrWhiteSpace(sku) || !AllowedSkuPattern().IsMatch(sku))
        {
            return Result<bool>.ValidationError(
                "SKU is required and must contain only English letters, numbers, '.', '_', or '-' without spaces.");
        }

        if (request.Price < 0)
        {
            return Result<bool>.ValidationError("Price cannot be negative.");
        }

        if (request.StockQuantity < 0)
        {
            return Result<bool>.ValidationError("Stock quantity cannot be negative.");
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> ValidateUpdate(UpdateProductVariantRequestModel? request)
    {
        if (request is null || request.VariantId <= 0)
        {
            return Result<bool>.ValidationError("Variant ID must be a positive number.");
        }

        if (request.ColorId <= 0 || request.SizeId <= 0)
        {
            return Result<bool>.ValidationError("Color and size are required.");
        }

        var sku = request.Sku?.Trim();
        if (string.IsNullOrWhiteSpace(sku) || !AllowedSkuPattern().IsMatch(sku))
        {
            return Result<bool>.ValidationError(
                "SKU is required and must contain only English letters, numbers, '.', '_', or '-' without spaces.");
        }

        if (request.Price < 0)
        {
            return Result<bool>.ValidationError("Price cannot be negative.");
        }

        return Result<bool>.Success(true);
    }
}
