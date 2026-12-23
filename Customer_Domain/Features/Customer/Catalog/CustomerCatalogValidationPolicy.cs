using Customer_Model.Features.Catalog;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Catalog;

public sealed class CustomerCatalogValidationPolicy
{
    private static readonly HashSet<string> AllowedSortOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        string.Empty,
        "newest",
        "price_asc",
        "price_desc",
        "name_asc",
        "name_desc"
    };

    public Result<bool> ValidateGetProducts(GetCustomerProductsRequestModel? request)
    {
        try
        {
            if (request is null)
            {
                return Result<bool>.Success(true);
            }

            if (request.CategoryId.HasValue && request.CategoryId.Value <= 0)
            {
                return Result<bool>.ValidationError("Please choose a valid category.");
            }

            if (request.ColorId.HasValue && request.ColorId.Value <= 0)
            {
                return Result<bool>.ValidationError("Please choose a valid color.");
            }

            if (request.SizeId.HasValue && request.SizeId.Value <= 0)
            {
                return Result<bool>.ValidationError("Please choose a valid size.");
            }

            if (request.MinPrice.HasValue && request.MinPrice.Value < 0)
            {
                return Result<bool>.ValidationError("Minimum price cannot be negative.");
            }

            if (request.MaxPrice.HasValue && request.MaxPrice.Value < 0)
            {
                return Result<bool>.ValidationError("Maximum price cannot be negative.");
            }

            if (request.MinPrice.HasValue
                && request.MaxPrice.HasValue
                && request.MinPrice.Value > request.MaxPrice.Value)
            {
                return Result<bool>.ValidationError("Minimum price cannot be greater than maximum price.");
            }

            if (request.PageNo < DevCode.DefaultPageNo)
            {
                return Result<bool>.ValidationError("Page number must be 1 or greater.");
            }

            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<bool>.ValidationError(pageSizeValidation.Message);
            }

            var normalizedSort = request.SortBy?.Trim() ?? string.Empty;
            if (!AllowedSortOptions.Contains(normalizedSort))
            {
                return Result<bool>.ValidationError("Please choose a valid sort option.");
            }

            return Result<bool>.Success(true);
        }
        catch
        {
            return Result<bool>.SystemError("Could not validate product filter options.");
        }
    }
}
