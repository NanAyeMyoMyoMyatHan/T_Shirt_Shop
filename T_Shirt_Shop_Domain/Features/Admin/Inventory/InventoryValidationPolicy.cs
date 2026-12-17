using T_Shirt_Shop_Model.Features.Inventory;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Inventory;

public sealed class InventoryValidationPolicy
{
    public Result<bool> ValidateAdjustStock(AdjustStockRequestModel? request)
    {
        if (request is null || request.VariantId <= 0)
        {
            return Result<bool>.ValidationError("Please select a valid variant.");
        }

        if (request.AdjustmentType == StockAdjustmentType.None)
        {
            return Result<bool>.ValidationError("Please select a valid stock adjustment type.");
        }

        if (request.AdjustmentType == StockAdjustmentType.SetActualStock)
        {
            if (request.Quantity < 0)
            {
                return Result<bool>.ValidationError("Actual stock quantity cannot be negative.");
            }
        }
        else if (request.Quantity <= 0)
        {
            return Result<bool>.ValidationError("Adjustment quantity must be a positive number.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Result<bool>.ValidationError("A reason is required for manual stock adjustments.");
        }

        return Result<bool>.Success(true);
    }
}
