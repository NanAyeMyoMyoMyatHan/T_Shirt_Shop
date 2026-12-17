using System.Text.RegularExpressions;
using T_Shirt_Shop_Model.Features.Products;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Product;

public sealed partial class ProductValidationPolicy
{
    [GeneratedRegex(@"^[A-Za-z0-9._-]+$")]
    private static partial Regex AllowedCodePattern();

    public Result<bool> ValidateCreate(CreateProductRequestModel? request)
    {
        if (request is null)
        {
            return Result<bool>.ValidationError("Product details were not provided.");
        }

        var basicValidation = ValidateBasicFields(
            request.ProductName,
            request.ProductCode,
            request.BasePrice);

        if (!basicValidation.IsSuccess)
        {
            return basicValidation;
        }

        if (request.Variants is not null && request.Variants.Count > 0)
        {
            var seenCombinations = new HashSet<(int ColorId, int SizeId)>();
            var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var variant in request.Variants)
            {
                if (variant.ColorId <= 0 || variant.SizeId <= 0)
                {
                    return Result<bool>.ValidationError("Every variant must specify a valid color and size.");
                }

                var sku = variant.Sku?.Trim();
                if (string.IsNullOrWhiteSpace(sku) || !AllowedCodePattern().IsMatch(sku))
                {
                    return Result<bool>.ValidationError(
                        "Each variant SKU is required and must contain only English letters, numbers, '.', '_', or '-' without spaces.");
                }

                if (variant.Price < 0)
                {
                    return Result<bool>.ValidationError("Variant price cannot be negative.");
                }

                if (variant.StockQuantity < 0)
                {
                    return Result<bool>.ValidationError("Variant initial stock cannot be negative.");
                }

                if (!seenCombinations.Add((variant.ColorId, variant.SizeId)))
                {
                    return Result<bool>.ValidationError("Duplicate color and size combinations are not allowed.");
                }

                if (!seenSkus.Add(sku))
                {
                    return Result<bool>.ValidationError($"Duplicate SKU '{sku}' found in variant list.");
                }
            }
        }

        return Result<bool>.Success(true);
    }

    public Result<bool> ValidateUpdate(UpdateProductRequestModel? request)
    {
        if (request is null || request.ProductId <= 0)
        {
            return Result<bool>.ValidationError("Product ID must be a positive number.");
        }

        return ValidateBasicFields(
            request.ProductName,
            request.ProductCode,
            request.BasePrice);
    }

    public Result<bool> ValidateProductId(int productId)
    {
        return productId > 0
            ? Result<bool>.Success(true)
            : Result<bool>.ValidationError("Product ID must be a positive number.");
    }

    private static Result<bool> ValidateBasicFields(
        string? productName,
        string? productCode,
        decimal basePrice)
    {
        if (string.IsNullOrWhiteSpace(productName))
        {
            return Result<bool>.ValidationError("Product name is required.");
        }

        var code = productCode?.Trim();
        if (string.IsNullOrWhiteSpace(code) || !AllowedCodePattern().IsMatch(code))
        {
            return Result<bool>.ValidationError(
                "Product code is required and must contain only English letters, numbers, '.', '_', or '-' without spaces.");
        }

        if (basePrice < 0)
        {
            return Result<bool>.ValidationError("Base price cannot be negative.");
        }

        return Result<bool>.Success(true);
    }
}
