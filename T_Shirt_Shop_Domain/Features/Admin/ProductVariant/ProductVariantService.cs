using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Inventory;
using T_Shirt_Shop_Model.Features.ProductVariants;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.ProductVariant;

public interface IProductVariantService
{
    Task<Result<GetProductVariantsResponseModel>> GetByProductIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<Result<BulkCreateProductVariantsResponseModel>> BulkCreateAsync(BulkCreateProductVariantsRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<UpdateProductVariantResponseModel>> UpdateAsync(UpdateProductVariantRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<DeleteProductVariantResponseModel>> DeleteAsync(DeleteProductVariantRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
}

public sealed class ProductVariantService : IProductVariantService
{
    private readonly AppDbContext _database;
    private readonly ProductVariantValidationPolicy _validationPolicy;
    private readonly ILogger<ProductVariantService> _logger;

    public ProductVariantService(
        AppDbContext database,
        ProductVariantValidationPolicy validationPolicy,
        ILogger<ProductVariantService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetProductVariantsResponseModel>> GetByProductIdAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (productId <= 0)
            {
                return Result<GetProductVariantsResponseModel>.ValidationError("Product ID must be positive.");
            }

            var variants = await _database.Database
                .SqlQuery<ProductVariantDetailModel>($"EXEC dbo.sp_GetProductVariantsByProductId @ProductId = {productId}")
                .ToListAsync(cancellationToken);

            return Result<GetProductVariantsResponseModel>.Success(new GetProductVariantsResponseModel
            {
                Variants = variants
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetByProductIdAsync => Failed loading variants. ProductId={ProductId}", productId);
            return Result<GetProductVariantsResponseModel>.SystemError("Could not load product variants.");
        }
    }

    public async Task<Result<BulkCreateProductVariantsResponseModel>> BulkCreateAsync(
        BulkCreateProductVariantsRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null || request.ProductId <= 0 || request.Variants.Count == 0)
            {
                return Result<BulkCreateProductVariantsResponseModel>.ValidationError("Select at least one variant to add.");
            }

            var productExists = await _database.TblProducts
                .AsNoTracking()
                .AnyAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (!productExists)
            {
                return Result<BulkCreateProductVariantsResponseModel>.NotFoundError("Product was not found.");
            }

            foreach (var item in request.Variants)
            {
                item.ProductId = request.ProductId;
                var validation = _validationPolicy.ValidateCreate(item);
                if (!validation.IsSuccess)
                {
                    return Result<BulkCreateProductVariantsResponseModel>.ValidationError(validation.Message);
                }
            }

            var existingVariants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => v.ProductId == request.ProductId && !v.IsDeleted)
                .Select(v => new { v.ColorId, v.SizeId })
                .ToListAsync(cancellationToken);

            var existingCombos = existingVariants.Select(v => (v.ColorId, v.SizeId)).ToHashSet();
            var seenBatchCombos = new HashSet<(int ColorId, int SizeId)>();
            var seenBatchSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in request.Variants)
            {
                var combo = (item.ColorId, item.SizeId);
                if (existingCombos.Contains(combo))
                {
                    return Result<BulkCreateProductVariantsResponseModel>.ConflictValidationError(
                        "One or more selected color-size combinations already exist for this product.");
                }

                if (!seenBatchCombos.Add(combo))
                {
                    return Result<BulkCreateProductVariantsResponseModel>.ValidationError(
                        "Duplicate color-size combinations detected in the request.");
                }

                var sku = item.Sku.Trim().ToUpperInvariant();
                if (!seenBatchSkus.Add(sku))
                {
                    return Result<BulkCreateProductVariantsResponseModel>.ValidationError(
                        $"Duplicate SKU '{sku}' in the request.");
                }
            }

            var requestedSkus = seenBatchSkus.ToList();
            var takenSku = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => !v.IsDeleted && requestedSkus.Contains(v.Sku.ToUpper()))
                .Select(v => v.Sku)
                .FirstOrDefaultAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(takenSku))
            {
                return Result<BulkCreateProductVariantsResponseModel>.ConflictValidationError(
                    $"SKU '{takenSku}' is already in use.");
            }

            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var nowUtc = DateTime.UtcNow;
            var entities = new List<TblProductVariant>();
            foreach (var item in request.Variants)
            {
                var entity = new TblProductVariant
                {
                    ProductId = request.ProductId,
                    ColorId = item.ColorId,
                    SizeId = item.SizeId,
                    Sku = item.Sku.Trim().ToUpperInvariant(),
                    Price = item.Price,
                    StockQuantity = item.StockQuantity,
                    ReservedQuantity = 0,
                    IsDeleted = false,
                    CreatedAt = nowUtc
                };
                _database.TblProductVariants.Add(entity);
                entities.Add(entity);
            }

            await _database.SaveChangesAsync(cancellationToken);

            foreach (var entity in entities.Where(e => e.StockQuantity > 0))
            {
                _database.TblStockMovements.Add(new TblStockMovement
                {
                    VariantId = entity.VariantId,
                    ProductId = entity.ProductId,
                    MovementType = StockMovementTypes.InitialStock,
                    PreviousQuantity = 0,
                    QuantityChanged = entity.StockQuantity,
                    NewQuantity = entity.StockQuantity,
                    Reason = "Initial stock on variant creation.",
                    PerformedBy = actingUserId > 0 ? actingUserId : null,
                    CreatedAt = nowUtc
                });
            }

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var refreshed = await GetByProductIdAsync(request.ProductId, cancellationToken);
            var createdIds = entities.Select(e => e.VariantId).ToHashSet();
            var createdDetails = refreshed.Data?.Variants.Where(v => createdIds.Contains(v.VariantId)).ToList()
                                 ?? new List<ProductVariantDetailModel>();

            return Result<BulkCreateProductVariantsResponseModel>.Success(
                new BulkCreateProductVariantsResponseModel
                {
                    ProductId = request.ProductId,
                    CreatedCount = entities.Count,
                    CreatedVariants = createdDetails
                },
                $"{entities.Count} variant(s) added successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] BulkCreateAsync => Failed adding variants.");
            return Result<BulkCreateProductVariantsResponseModel>.SystemError("Could not add product variants.");
        }
    }

    public async Task<Result<UpdateProductVariantResponseModel>> UpdateAsync(
        UpdateProductVariantRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateUpdate(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateProductVariantResponseModel>.ValidationError(validation.Message);
            }

            var variant = await _database.TblProductVariants
                .FirstOrDefaultAsync(v => v.VariantId == request.VariantId && !v.IsDeleted, cancellationToken);

            if (variant is null)
            {
                return Result<UpdateProductVariantResponseModel>.NotFoundError("Variant was not found.");
            }

            var hasOrderHistory = await _database.TblOrderItems
                .AsNoTracking()
                .AnyAsync(oi => oi.VariantId == variant.VariantId, cancellationToken);

            var requestedSku = request.Sku.Trim().ToUpperInvariant();

            if (hasOrderHistory)
            {
                var identityChanged = variant.ColorId != request.ColorId
                                      || variant.SizeId != request.SizeId
                                      || !string.Equals(variant.Sku, requestedSku, StringComparison.OrdinalIgnoreCase);

                if (identityChanged)
                {
                    return Result<UpdateProductVariantResponseModel>.ValidationError(
                        "This variant has order history. Color, size, and SKU cannot be changed to preserve historical order accuracy.");
                }
            }
            else
            {
                var duplicateCombo = await _database.TblProductVariants
                    .AsNoTracking()
                    .AnyAsync(v => !v.IsDeleted
                                   && v.ProductId == variant.ProductId
                                   && v.VariantId != variant.VariantId
                                   && v.ColorId == request.ColorId
                                   && v.SizeId == request.SizeId,
                        cancellationToken);

                if (duplicateCombo)
                {
                    return Result<UpdateProductVariantResponseModel>.ConflictValidationError(
                        "Another variant for this product already uses this color and size.");
                }

                var duplicateSku = await _database.TblProductVariants
                    .AsNoTracking()
                    .AnyAsync(v => !v.IsDeleted
                                   && v.VariantId != variant.VariantId
                                   && v.Sku.ToUpper() == requestedSku,
                        cancellationToken);

                if (duplicateSku)
                {
                    return Result<UpdateProductVariantResponseModel>.ConflictValidationError(
                        $"SKU '{requestedSku}' is already used by another variant.");
                }

                variant.ColorId = request.ColorId;
                variant.SizeId = request.SizeId;
                variant.Sku = requestedSku;
            }

            variant.Price = request.Price;
            variant.UpdatedAt = DateTime.UtcNow;

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] UpdateAsync => Variant updated. VariantId={VariantId}, HasOrderHistory={HasOrderHistory}",
                variant.VariantId,
                hasOrderHistory);

            return Result<UpdateProductVariantResponseModel>.Success(
                new UpdateProductVariantResponseModel
                {
                    VariantId = variant.VariantId,
                    ProductId = variant.ProductId,
                    ColorId = variant.ColorId,
                    SizeId = variant.SizeId,
                    Sku = variant.Sku,
                    Price = variant.Price,
                    StockQuantity = variant.StockQuantity,
                    ReservedQuantity = variant.ReservedQuantity
                },
                "Variant updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] UpdateAsync => Failed updating variant. VariantId={VariantId}", request?.VariantId ?? 0);
            return Result<UpdateProductVariantResponseModel>.SystemError("Could not update variant.");
        }
    }

    public async Task<Result<DeleteProductVariantResponseModel>> DeleteAsync(
        DeleteProductVariantRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null || request.VariantId <= 0)
            {
                return Result<DeleteProductVariantResponseModel>.ValidationError("Variant ID must be positive.");
            }

            var variant = await _database.TblProductVariants
                .FirstOrDefaultAsync(v => v.VariantId == request.VariantId && !v.IsDeleted, cancellationToken);

            if (variant is null)
            {
                return Result<DeleteProductVariantResponseModel>.NotFoundError("Variant was not found.");
            }

            var hasOrderHistory = await _database.TblOrderItems
                .AsNoTracking()
                .AnyAsync(oi => oi.VariantId == variant.VariantId, cancellationToken);

            if (hasOrderHistory)
            {
                return Result<DeleteProductVariantResponseModel>.ValidationError(
                    "This variant has order history and cannot be deleted.");
            }

            var hasCartReferences = await _database.TblCartItems
                .AsNoTracking()
                .AnyAsync(ci => !ci.IsDeleted && ci.VariantId == variant.VariantId, cancellationToken);

            if (hasCartReferences)
            {
                return Result<DeleteProductVariantResponseModel>.ValidationError(
                    "This variant is currently in a customer's shopping cart and cannot be deleted.");
            }

            var nowUtc = DateTime.UtcNow;
            variant.IsDeleted = true;
            variant.DeletedAt = nowUtc;
            variant.DeletedBy = actingUserId > 0 ? actingUserId : null;
            variant.UpdatedAt = nowUtc;

            await _database.SaveChangesAsync(cancellationToken);

            return Result<DeleteProductVariantResponseModel>.Success(
                new DeleteProductVariantResponseModel { VariantId = variant.VariantId, IsDeleted = true },
                "Variant deleted successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] DeleteAsync => Failed deleting variant. VariantId={VariantId}", request?.VariantId ?? 0);
            return Result<DeleteProductVariantResponseModel>.SystemError("Could not delete variant.");
        }
    }
}
