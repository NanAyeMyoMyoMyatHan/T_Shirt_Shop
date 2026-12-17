using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Domain.Features.Admin.Product;
using T_Shirt_Shop_Model.Features.Inventory;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Inventory;

public interface IInventoryService
{
    Task<Result<GetInventoryPagedListResponseModel>> GetInventoryPagedListAsync(GetInventoryPagedListRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<AdjustStockResponseModel>> AdjustStockAsync(AdjustStockRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<GetStockMovementsPagedListResponseModel>> GetStockMovementsAsync(GetStockMovementsPagedListRequestModel request, CancellationToken cancellationToken = default);
}

public sealed class InventoryService : IInventoryService
{
    private readonly AppDbContext _database;
    private readonly InventoryValidationPolicy _validationPolicy;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        AppDbContext database,
        InventoryValidationPolicy validationPolicy,
        ILogger<InventoryService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetInventoryPagedListResponseModel>> GetInventoryPagedListAsync(
        GetInventoryPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetInventoryPagedListResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var searchTerm = string.IsNullOrWhiteSpace(request.SearchTerm) ? null : request.SearchTerm.Trim();
            var stockFilter = string.IsNullOrWhiteSpace(request.StockFilter) ? StockStatusFilters.All : request.StockFilter.Trim();

            var rows = await _database.Database
                .SqlQuery<InventoryRecord>(
                    $"EXEC dbo.sp_GetInventoryPagedList @SearchTerm = {searchTerm}, @StockFilter = {stockFilter}, @LowStockThreshold = {ProductService.DefaultLowStockThreshold}, @PageNo = {pageNo}, @PageSize = {request.PageSize}")
                .ToListAsync(cancellationToken);

            var totalCount = rows.FirstOrDefault()?.TotalCount ?? 0;
            var items = rows.Select(r => new InventoryItemModel
            {
                VariantId = r.VariantId,
                ProductId = r.ProductId,
                ProductName = r.ProductName,
                ProductCode = r.ProductCode,
                ProductIsActive = r.ProductIsActive,
                ProductIsArchived = r.ProductIsArchived,
                PrimaryImageUrl = r.PrimaryImageUrl,
                Sku = r.Sku,
                ColorId = r.ColorId,
                ColorName = r.ColorName,
                ColorCode = r.ColorCode,
                SizeId = r.SizeId,
                SizeName = r.SizeName,
                StockQuantity = r.StockQuantity,
                ReservedQuantity = r.ReservedQuantity,
                AvailableQuantity = r.AvailableQuantity,
                LastUpdated = r.LastUpdated
            }).ToList();

            return Result<GetInventoryPagedListResponseModel>.Success(new GetInventoryPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo.ClampPageNo(totalCount, request.PageSize),
                PageSize = request.PageSize,
                LowStockThreshold = ProductService.DefaultLowStockThreshold
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetInventoryPagedListAsync => Failed loading inventory.");
            return Result<GetInventoryPagedListResponseModel>.SystemError("Could not load inventory list.");
        }
    }

    public async Task<Result<AdjustStockResponseModel>> AdjustStockAsync(
        AdjustStockRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateAdjustStock(request);
            if (!validation.IsSuccess)
            {
                return Result<AdjustStockResponseModel>.ValidationError(validation.Message);
            }

            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var variant = await _database.TblProductVariants
                .FirstOrDefaultAsync(v => v.VariantId == request.VariantId && !v.IsDeleted, cancellationToken);

            if (variant is null)
            {
                return Result<AdjustStockResponseModel>.NotFoundError("Variant was not found.");
            }

            var previousQuantity = variant.StockQuantity;
            var newQuantity = request.AdjustmentType switch
            {
                StockAdjustmentType.StockIn => previousQuantity + request.Quantity,
                StockAdjustmentType.StockOut => previousQuantity - request.Quantity,
                StockAdjustmentType.Damaged => previousQuantity - request.Quantity,
                StockAdjustmentType.SetActualStock => request.Quantity,
                _ => previousQuantity
            };

            if (newQuantity < 0)
            {
                return Result<AdjustStockResponseModel>.ValidationError(
                    $"Stock cannot become negative. Current stock is {previousQuantity}.");
            }

            if (newQuantity < variant.ReservedQuantity)
            {
                return Result<AdjustStockResponseModel>.ValidationError(
                    $"Stock cannot be reduced below reserved order quantity ({variant.ReservedQuantity}).");
            }

            var movementType = request.AdjustmentType switch
            {
                StockAdjustmentType.StockIn => StockMovementTypes.ManualStockIn,
                StockAdjustmentType.StockOut => StockMovementTypes.ManualStockOut,
                StockAdjustmentType.Damaged => StockMovementTypes.DamagedItems,
                StockAdjustmentType.SetActualStock => StockMovementTypes.StockCorrection,
                _ => StockMovementTypes.StockCorrection
            };

            var nowUtc = DateTime.UtcNow;
            var delta = newQuantity - previousQuantity;
            variant.StockQuantity = newQuantity;
            variant.UpdatedAt = nowUtc;

            _database.TblStockMovements.Add(new TblStockMovement
            {
                VariantId = variant.VariantId,
                ProductId = variant.ProductId,
                MovementType = movementType,
                PreviousQuantity = previousQuantity,
                QuantityChanged = delta,
                NewQuantity = newQuantity,
                Reason = request.Reason.Trim(),
                PerformedBy = actingUserId > 0 ? actingUserId : null,
                CreatedAt = nowUtc
            });

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] AdjustStockAsync => Stock adjusted. VariantId={VariantId}, Previous={Previous}, New={New}",
                variant.VariantId,
                previousQuantity,
                newQuantity);

            return Result<AdjustStockResponseModel>.Success(
                new AdjustStockResponseModel
                {
                    VariantId = variant.VariantId,
                    Sku = variant.Sku,
                    PreviousQuantity = previousQuantity,
                    QuantityChanged = delta,
                    NewQuantity = newQuantity,
                    ReservedQuantity = variant.ReservedQuantity,
                    AvailableQuantity = newQuantity - variant.ReservedQuantity,
                    MovementType = movementType,
                    UpdatedAt = nowUtc
                },
                $"Stock for {variant.Sku} updated to {newQuantity}.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<AdjustStockResponseModel>.ConflictValidationError(
                "Stock was modified by another operation. Please refresh and try again.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] AdjustStockAsync => Failed adjusting stock. VariantId={VariantId}", request?.VariantId ?? 0);
            return Result<AdjustStockResponseModel>.SystemError("Could not adjust stock. Please try again.");
        }
    }

    public async Task<Result<GetStockMovementsPagedListResponseModel>> GetStockMovementsAsync(
        GetStockMovementsPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetStockMovementsPagedListResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var movementType = string.IsNullOrWhiteSpace(request.MovementType) ? null : request.MovementType.Trim();

            var rows = await _database.Database
                .SqlQuery<StockMovementRecord>(
                    $"EXEC dbo.sp_GetStockMovementsPagedList @ProductId = {request.ProductId}, @VariantId = {request.VariantId}, @MovementType = {movementType}, @PageNo = {pageNo}, @PageSize = {request.PageSize}")
                .ToListAsync(cancellationToken);

            var totalCount = rows.FirstOrDefault()?.TotalCount ?? 0;
            var items = rows.Select(r => new StockMovementItemModel
            {
                StockMovementId = r.StockMovementId,
                VariantId = r.VariantId,
                ProductId = r.ProductId,
                ProductName = r.ProductName,
                ProductCode = r.ProductCode,
                Sku = r.Sku,
                MovementType = r.MovementType,
                PreviousQuantity = r.PreviousQuantity,
                QuantityChanged = r.QuantityChanged,
                NewQuantity = r.NewQuantity,
                Reason = r.Reason,
                OrderId = r.OrderId,
                OrderNumber = r.OrderNumber,
                PerformedBy = r.PerformedBy,
                PerformedByName = r.PerformedByName,
                CreatedAt = r.CreatedAt
            }).ToList();

            return Result<GetStockMovementsPagedListResponseModel>.Success(new GetStockMovementsPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo.ClampPageNo(totalCount, request.PageSize),
                PageSize = request.PageSize
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetStockMovementsAsync => Failed loading stock history.");
            return Result<GetStockMovementsPagedListResponseModel>.SystemError("Could not load stock movement history.");
        }
    }

    private sealed class InventoryRecord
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
        public int TotalCount { get; set; }
    }

    private sealed class StockMovementRecord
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
        public int TotalCount { get; set; }
    }
}
