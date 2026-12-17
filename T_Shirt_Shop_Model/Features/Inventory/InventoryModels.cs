using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Model.Features.Inventory;

public enum StockAdjustmentType
{
    None = 0,
    StockIn = 1,
    StockOut = 2,
    SetActualStock = 3,
    Damaged = 4
}

public static class StockMovementTypes
{
    public const string InitialStock = "Initial Stock";
    public const string CustomerOrder = "Customer Order";
    public const string OrderCancellationRestock = "Order Cancellation / Restock";
    public const string ManualStockIn = "Manual Stock In";
    public const string ManualStockOut = "Manual Stock Out";
    public const string StockCorrection = "Stock Correction";
    public const string DamagedItems = "Damaged Items";
}

public static class StockStatusFilters
{
    public const string All = "All";
    public const string InStock = "InStock";
    public const string LowStock = "LowStock";
    public const string OutOfStock = "OutOfStock";
}

public sealed class GetInventoryPagedListRequestModel
{
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
    public string? SearchTerm { get; set; }
    public string StockFilter { get; set; } = StockStatusFilters.All;
}

public sealed class InventoryItemModel
{
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public bool ProductIsActive { get; set; }
    public bool ProductIsArchived { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int ColorId { get; set; }
    public string ColorName { get; set; } = string.Empty;
    public string? ColorCode { get; set; }
    public int SizeId { get; set; }
    public string SizeName { get; set; } = string.Empty;
    public int StockQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public DateTime LastUpdated { get; set; }
}

public sealed class GetInventoryPagedListResponseModel
{
    public IReadOnlyList<InventoryItemModel> Items { get; set; } = Array.Empty<InventoryItemModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
    public int LowStockThreshold { get; set; } = 5;
}

public sealed class AdjustStockRequestModel
{
    public int VariantId { get; set; }
    public StockAdjustmentType AdjustmentType { get; set; }
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public sealed class AdjustStockResponseModel
{
    public int VariantId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public int PreviousQuantity { get; set; }
    public int QuantityChanged { get; set; }
    public int NewQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public string MovementType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public sealed class GetStockMovementsPagedListRequestModel
{
    public int? ProductId { get; set; }
    public int? VariantId { get; set; }
    public string? MovementType { get; set; }
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
}

public sealed class StockMovementItemModel
{
    public int StockMovementId { get; set; }
    public int VariantId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ProductCode { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string MovementType { get; set; } = string.Empty;
    public int PreviousQuantity { get; set; }
    public int QuantityChanged { get; set; }
    public int NewQuantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public int? PerformedBy { get; set; }
    public string? PerformedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class GetStockMovementsPagedListResponseModel
{
    public IReadOnlyList<StockMovementItemModel> Items { get; set; } = Array.Empty<StockMovementItemModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}
