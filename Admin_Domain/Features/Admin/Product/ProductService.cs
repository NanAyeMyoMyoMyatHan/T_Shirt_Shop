using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Model.Features.Inventory;
using Admin_Model.Features.ProductImages;
using Admin_Model.Features.Products;
using Admin_Model.Features.ProductVariants;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Product;

public interface IProductService
{
    Task<Result<GetProductCategoriesResponseModel>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<Result<GetProductListSummaryResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<Result<GetProductsPagedListResponseModel>> GetPagedListAsync(GetProductsPagedListRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<GetProductDetailResponseModel>> GetDetailAsync(GetProductRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<CheckProductNameWarningResponseModel>> CheckSimilarNameWarningAsync(CheckProductNameWarningRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<CreateProductResponseModel>> CreateAsync(CreateProductRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<UpdateProductResponseModel>> UpdateAsync(UpdateProductRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<ArchiveProductResponseModel>> ArchiveAsync(ArchiveProductRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
    Task<Result<ArchiveProductResponseModel>> RestoreAsync(RestoreProductRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<DeleteProductResponseModel>> DeleteAsync(DeleteProductRequestModel request, int actingUserId = 0, CancellationToken cancellationToken = default);
}

public sealed class ProductService : IProductService
{
    public const int DefaultLowStockThreshold = 5;

    private readonly AppDbContext _database;
    private readonly ProductValidationPolicy _validationPolicy;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        AppDbContext database,
        ProductValidationPolicy validationPolicy,
        ILogger<ProductService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetProductCategoriesResponseModel>> GetCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var categories = await _database.TblCategories
                .AsNoTracking()
                .Where(c => c.IsActive && !c.IsDeleted)
                .OrderBy(c => c.CategoryId)
                .Select(c => new ProductCategoryOptionModel
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName
                })
                .ToListAsync(cancellationToken);

            return Result<GetProductCategoriesResponseModel>.Success(
                new GetProductCategoriesResponseModel { Categories = categories },
                "Categories loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetCategoriesAsync => Failed loading product categories.");
            return Result<GetProductCategoriesResponseModel>.SystemError("Could not load product categories.");
        }
    }

    public async Task<Result<GetProductListSummaryResponseModel>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var records = await _database.Database
                .SqlQuery<ProductSummaryRecord>($"EXEC dbo.sp_GetProductListSummary @LowStockThreshold = {DefaultLowStockThreshold}")
                .ToListAsync(cancellationToken);

            var record = records.FirstOrDefault();
            return Result<GetProductListSummaryResponseModel>.Success(new GetProductListSummaryResponseModel
            {
                TotalProducts = record?.TotalProducts ?? 0,
                ActiveProducts = record?.ActiveProducts ?? 0,
                LowStockProducts = record?.LowStockProducts ?? 0,
                ArchivedProducts = record?.ArchivedProducts ?? 0,
                LowStockThreshold = DefaultLowStockThreshold
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetSummaryAsync => Failed to load product summary.");
            return Result<GetProductListSummaryResponseModel>.SystemError("Could not load product summary.");
        }
    }

    public async Task<Result<GetProductsPagedListResponseModel>> GetPagedListAsync(
        GetProductsPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var pageSizeValidation = request.PageSize.ValidatePageSize();
            if (!pageSizeValidation.IsSuccess)
            {
                return Result<GetProductsPagedListResponseModel>.ValidationError(pageSizeValidation.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var searchTerm = string.IsNullOrWhiteSpace(request.SearchTerm) ? null : request.SearchTerm.Trim();
            var statusFilter = string.IsNullOrWhiteSpace(request.StatusFilter) ? ProductStatusFilters.All : request.StatusFilter.Trim();

            var rows = await _database.Database
                .SqlQuery<ProductListRecord>(
                    $"EXEC dbo.sp_GetProductsPagedList @SearchTerm = {searchTerm}, @StatusFilter = {statusFilter}, @LowStockThreshold = {DefaultLowStockThreshold}, @PageNo = {pageNo}, @PageSize = {request.PageSize}")
                .ToListAsync(cancellationToken);

            var totalCount = rows.FirstOrDefault()?.TotalCount ?? 0;
            var items = rows.Select(row => new ProductListItemModel
            {
                ProductId = row.ProductId,
                ProductName = row.ProductName,
                ProductCode = row.ProductCode,
                Description = row.Description,
                BasePrice = row.BasePrice,
                IsActive = row.IsActive,
                IsArchived = row.IsArchived,
                CreatedAt = row.CreatedAt,
                UpdatedAt = row.UpdatedAt,
                PrimaryImageUrl = row.PrimaryImageUrl,
                VariantCount = row.VariantCount,
                TotalStock = row.TotalStock,
                TotalReserved = row.TotalReserved,
                MinVariantPrice = row.MinVariantPrice,
                MaxVariantPrice = row.MaxVariantPrice,
                HasOrderHistory = row.HasOrderHistory
            }).ToList();

            return Result<GetProductsPagedListResponseModel>.Success(new GetProductsPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo.ClampPageNo(totalCount, request.PageSize),
                PageSize = request.PageSize
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetPagedListAsync => Failed to load product list.");
            return Result<GetProductsPagedListResponseModel>.SystemError("Could not load products. Please try again.");
        }
    }

    public async Task<Result<GetProductDetailResponseModel>> GetDetailAsync(
        GetProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateProductId(request.ProductId);
            if (!idValidation.IsSuccess)
            {
                return Result<GetProductDetailResponseModel>.ValidationError(idValidation.Message);
            }

            var product = await _database.TblProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (product is null)
            {
                return Result<GetProductDetailResponseModel>.NotFoundError("Product was not found.");
            }

            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(img => img.ProductId == product.ProductId && !img.IsDeleted)
                .OrderByDescending(img => img.IsPrimary)
                .ThenBy(img => img.DisplayOrder)
                .ThenBy(img => img.ImageId)
                .Select(img => new ProductImageResponseModel
                {
                    ImageId = img.ImageId,
                    ProductId = img.ProductId,
                    ImageUrl = img.ImageUrl,
                    IsPrimary = img.IsPrimary,
                    DisplayOrder = img.DisplayOrder
                })
                .ToListAsync(cancellationToken);

            var variants = await _database.Database
                .SqlQuery<ProductVariantDetailModel>($"EXEC dbo.sp_GetProductVariantsByProductId @ProductId = {product.ProductId}")
                .ToListAsync(cancellationToken);

            var orderHistory = await _database.Database
                .SqlQuery<ProductOrderHistoryItemModel>($"EXEC dbo.sp_GetProductOrderHistory @ProductId = {product.ProductId}")
                .ToListAsync(cancellationToken);

            var response = new GetProductDetailResponseModel
            {
                Product = MapProduct(product),
                Images = images,
                Variants = variants,
                OrderHistory = orderHistory,
                HasOrderHistory = orderHistory.Count > 0 || variants.Any(v => v.HasOrderHistory),
                TotalStock = variants.Sum(v => v.StockQuantity),
                TotalReserved = variants.Sum(v => v.ReservedQuantity)
            };

            return Result<GetProductDetailResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] GetDetailAsync => Failed to load product detail. ProductId={ProductId}",
                request.ProductId);
            return Result<GetProductDetailResponseModel>.SystemError("Could not load product details.");
        }
    }

    public async Task<Result<CheckProductNameWarningResponseModel>> CheckSimilarNameWarningAsync(
        CheckProductNameWarningRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var trimmedName = request?.ProductName?.Trim();
            if (string.IsNullOrWhiteSpace(trimmedName) || trimmedName.Length < 3)
            {
                return Result<CheckProductNameWarningResponseModel>.Success(new CheckProductNameWarningResponseModel());
            }

            var excludeId = request?.ExcludeProductId ?? 0;
            var matches = await _database.TblProducts
                .AsNoTracking()
                .Where(p => !p.IsDeleted
                            && p.ProductId != excludeId
                            && p.ProductName.ToLower().Contains(trimmedName.ToLower()))
                .OrderBy(p => p.ProductName)
                .Take(5)
                .Select(p => new SimilarProductMatchModel
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    ProductCode = p.ProductCode
                })
                .ToListAsync(cancellationToken);

            return Result<CheckProductNameWarningResponseModel>.Success(new CheckProductNameWarningResponseModel
            {
                HasSimilarProducts = matches.Count > 0,
                WarningMessage = matches.Count > 0
                    ? $"Found {matches.Count} existing product(s) with a similar name. Verify you are not creating a duplicate product for a new color or size."
                    : null,
                Matches = matches
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] CheckSimilarNameWarningAsync => Failed checking similar names.");
            return Result<CheckProductNameWarningResponseModel>.Success(new CheckProductNameWarningResponseModel());
        }
    }

    public async Task<Result<CreateProductResponseModel>> CreateAsync(
        CreateProductRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("[Admin_Domain] CreateAsync => Creating new product.");

            var validation = _validationPolicy.ValidateCreate(request);
            if (!validation.IsSuccess)
            {
                return Result<CreateProductResponseModel>.ValidationError(validation.Message);
            }

            var normalizedCode = request.ProductCode.Trim().ToUpperInvariant();
            var existingProduct = await _database.TblProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => !p.IsDeleted && p.ProductCode != null && p.ProductCode.ToLower() == normalizedCode.ToLower(),
                    cancellationToken);

            if (existingProduct is not null)
            {
                var duplicateData = new CreateProductResponseModel
                {
                    ExistingProductIdWithSameCode = existingProduct.ProductId
                };

                return Result<CreateProductResponseModel>.ConflictValidationError(
                    "A product with this code already exists. Open the existing product to add new colors, sizes, or variants.",
                    duplicateData);
            }

            if (request.Variants.Count > 0)
            {
                var requestedSkus = request.Variants.Select(v => v.Sku.Trim().ToUpperInvariant()).ToList();
                var existingSku = await _database.TblProductVariants
                    .AsNoTracking()
                    .Where(v => !v.IsDeleted && requestedSkus.Contains(v.Sku.ToUpper()))
                    .Select(v => v.Sku)
                    .FirstOrDefaultAsync(cancellationToken);

                if (!string.IsNullOrWhiteSpace(existingSku))
                {
                    return Result<CreateProductResponseModel>.ConflictValidationError(
                        $"SKU '{existingSku}' is already assigned to another variant.");
                }
            }

            await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

            var nowUtc = DateTime.UtcNow;
            var product = new TblProduct
            {
                ProductName = request.ProductName.Trim(),
                ProductCode = normalizedCode,
                CategoryId = request.CategoryId,
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                BasePrice = request.BasePrice,
                IsActive = request.IsActive,
                IsArchived = false,
                IsDeleted = false,
                CreatedAt = nowUtc
            };

            _database.TblProducts.Add(product);
            await _database.SaveChangesAsync(cancellationToken);

            if (request.Images is not null && request.Images.Count > 0)
            {
                var hasPrimary = request.Images.Any(img => img.IsPrimary);
                for (var index = 0; index < request.Images.Count; index++)
                {
                    var img = request.Images[index];
                    if (string.IsNullOrWhiteSpace(img.ImageUrl))
                    {
                        continue;
                    }

                    _database.TblProductImages.Add(new TblProductImage
                    {
                        ProductId = product.ProductId,
                        ImageUrl = img.ImageUrl.Trim(),
                        IsPrimary = hasPrimary ? img.IsPrimary : index == 0,
                        DisplayOrder = img.DisplayOrder > 0 ? img.DisplayOrder : index + 1,
                        IsDeleted = false,
                        CreatedAt = nowUtc
                    });
                }
            }

            var createdVariants = new List<TblProductVariant>();
            if (request.Variants is not null && request.Variants.Count > 0)
            {
                foreach (var variantInput in request.Variants)
                {
                    var variant = new TblProductVariant
                    {
                        ProductId = product.ProductId,
                        ColorId = variantInput.ColorId,
                        SizeId = variantInput.SizeId,
                        Sku = variantInput.Sku.Trim().ToUpperInvariant(),
                        Price = variantInput.Price,
                        StockQuantity = variantInput.StockQuantity,
                        ReservedQuantity = 0,
                        IsDeleted = false,
                        CreatedAt = nowUtc
                    };
                    _database.TblProductVariants.Add(variant);
                    createdVariants.Add(variant);
                }
            }

            await _database.SaveChangesAsync(cancellationToken);

            foreach (var variant in createdVariants.Where(v => v.StockQuantity > 0))
            {
                _database.TblStockMovements.Add(new TblStockMovement
                {
                    VariantId = variant.VariantId,
                    ProductId = product.ProductId,
                    MovementType = StockMovementTypes.InitialStock,
                    PreviousQuantity = 0,
                    QuantityChanged = variant.StockQuantity,
                    NewQuantity = variant.StockQuantity,
                    Reason = "Initial stock on product creation.",
                    PerformedBy = actingUserId > 0 ? actingUserId : null,
                    CreatedAt = nowUtc
                });
            }

            await _database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] CreateAsync => Product created successfully. ProductId={ProductId}, ProductCode={ProductCode}",
                product.ProductId,
                product.ProductCode);

            var response = new CreateProductResponseModel
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName,
                ProductCode = product.ProductCode,
                Description = product.Description,
                BasePrice = product.BasePrice,
                IsActive = product.IsActive,
                IsArchived = product.IsArchived,
                CreatedAt = product.CreatedAt
            };

            return Result<CreateProductResponseModel>.Success(response, "Product created successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] CreateAsync => Failed to create product.");
            return Result<CreateProductResponseModel>.SystemError("Could not create the product. Please try again.");
        }
    }

    public async Task<Result<UpdateProductResponseModel>> UpdateAsync(
        UpdateProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateUpdate(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateProductResponseModel>.ValidationError(validation.Message);
            }

            var product = await _database.TblProducts
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (product is null)
            {
                return Result<UpdateProductResponseModel>.NotFoundError("Product was not found.");
            }

            var normalizedCode = request.ProductCode.Trim().ToUpperInvariant();
            var duplicateCode = await _database.TblProducts
                .AsNoTracking()
                .AnyAsync(
                    p => !p.IsDeleted
                         && p.ProductId != request.ProductId
                         && p.ProductCode != null
                         && p.ProductCode.ToLower() == normalizedCode.ToLower(),
                    cancellationToken);

            if (duplicateCode)
            {
                return Result<UpdateProductResponseModel>.ConflictValidationError(
                    "Another product already uses this product code.");
            }

            var nowUtc = DateTime.UtcNow;
            product.ProductName = request.ProductName.Trim();
            product.ProductCode = normalizedCode;
            product.CategoryId = request.CategoryId;
            product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            product.BasePrice = request.BasePrice;
            product.IsActive = request.IsActive;
            product.UpdatedAt = nowUtc;

            if (request.Images is not null)
            {
                var existingImages = await _database.TblProductImages
                    .Where(img => img.ProductId == product.ProductId && !img.IsDeleted)
                    .ToListAsync(cancellationToken);

                foreach (var oldImage in existingImages)
                {
                    oldImage.IsDeleted = true;
                    oldImage.DeletedAt = nowUtc;
                }

                var hasPrimary = request.Images.Any(img => img.IsPrimary);
                for (var index = 0; index < request.Images.Count; index++)
                {
                    var img = request.Images[index];
                    if (string.IsNullOrWhiteSpace(img.ImageUrl))
                    {
                        continue;
                    }

                    _database.TblProductImages.Add(new TblProductImage
                    {
                        ProductId = product.ProductId,
                        ImageUrl = img.ImageUrl.Trim(),
                        IsPrimary = hasPrimary ? img.IsPrimary : index == 0,
                        DisplayOrder = img.DisplayOrder > 0 ? img.DisplayOrder : index + 1,
                        IsDeleted = false,
                        CreatedAt = nowUtc
                    });
                }
            }

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateAsync => Product updated successfully. ProductId={ProductId}",
                product.ProductId);

            return Result<UpdateProductResponseModel>.Success(
                new UpdateProductResponseModel
                {
                    ProductId = product.ProductId,
                    ProductName = product.ProductName,
                    ProductCode = product.ProductCode,
                    Description = product.Description,
                    BasePrice = product.BasePrice,
                    IsActive = product.IsActive,
                    IsArchived = product.IsArchived,
                    ArchivedAt = product.ArchivedAt,
                    CreatedAt = product.CreatedAt,
                    UpdatedAt = product.UpdatedAt
                },
                "Product updated successfully. Existing order history snapshots remain unchanged.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] UpdateAsync => Failed to update product. ProductId={ProductId}",
                request?.ProductId ?? 0);
            return Result<UpdateProductResponseModel>.SystemError("Could not update product. Please try again.");
        }
    }

    public async Task<Result<ArchiveProductResponseModel>> ArchiveAsync(
        ArchiveProductRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateProductId(request.ProductId);
            if (!idValidation.IsSuccess)
            {
                return Result<ArchiveProductResponseModel>.ValidationError(idValidation.Message);
            }

            var product = await _database.TblProducts
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (product is null)
            {
                return Result<ArchiveProductResponseModel>.NotFoundError("Product was not found.");
            }

            var nowUtc = DateTime.UtcNow;
            product.IsArchived = true;
            product.IsActive = false;
            product.ArchivedAt = nowUtc;
            product.ArchivedBy = actingUserId > 0 ? actingUserId : null;
            product.UpdatedAt = nowUtc;

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] ArchiveAsync => Product archived. ProductId={ProductId}",
                product.ProductId);

            return Result<ArchiveProductResponseModel>.Success(
                new ArchiveProductResponseModel
                {
                    ProductId = product.ProductId,
                    IsArchived = true,
                    IsActive = false,
                    ArchivedAt = product.ArchivedAt
                },
                $"Product '{product.ProductName}' archived. Existing order history remains intact.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] ArchiveAsync => Failed to archive product. ProductId={ProductId}",
                request.ProductId);
            return Result<ArchiveProductResponseModel>.SystemError("Could not archive product.");
        }
    }

    public async Task<Result<ArchiveProductResponseModel>> RestoreAsync(
        RestoreProductRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateProductId(request.ProductId);
            if (!idValidation.IsSuccess)
            {
                return Result<ArchiveProductResponseModel>.ValidationError(idValidation.Message);
            }

            var product = await _database.TblProducts
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (product is null)
            {
                return Result<ArchiveProductResponseModel>.NotFoundError("Product was not found.");
            }

            product.IsArchived = false;
            product.IsActive = true;
            product.ArchivedAt = null;
            product.ArchivedBy = null;
            product.UpdatedAt = DateTime.UtcNow;

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] RestoreAsync => Product restored. ProductId={ProductId}",
                product.ProductId);

            return Result<ArchiveProductResponseModel>.Success(
                new ArchiveProductResponseModel
                {
                    ProductId = product.ProductId,
                    IsArchived = false,
                    IsActive = true,
                    ArchivedAt = null
                },
                $"Product '{product.ProductName}' restored to active catalog.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] RestoreAsync => Failed to restore product. ProductId={ProductId}",
                request.ProductId);
            return Result<ArchiveProductResponseModel>.SystemError("Could not restore product.");
        }
    }

    public async Task<Result<DeleteProductResponseModel>> DeleteAsync(
        DeleteProductRequestModel request,
        int actingUserId = 0,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idValidation = _validationPolicy.ValidateProductId(request.ProductId);
            if (!idValidation.IsSuccess)
            {
                return Result<DeleteProductResponseModel>.ValidationError(idValidation.Message);
            }

            var product = await _database.TblProducts
                .FirstOrDefaultAsync(p => p.ProductId == request.ProductId && !p.IsDeleted, cancellationToken);

            if (product is null)
            {
                return Result<DeleteProductResponseModel>.NotFoundError("Product was not found.");
            }

            var variantIds = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => v.ProductId == product.ProductId)
                .Select(v => v.VariantId)
                .ToListAsync(cancellationToken);

            if (variantIds.Count > 0)
            {
                var hasOrderHistory = await _database.TblOrderItems
                    .AsNoTracking()
                    .AnyAsync(oi => variantIds.Contains(oi.VariantId), cancellationToken);

                if (hasOrderHistory)
                {
                    return Result<DeleteProductResponseModel>.ValidationError(
                        "This product has order history and cannot be deleted. Please archive it instead.");
                }

                var hasCartItems = await _database.TblCartItems
                    .AsNoTracking()
                    .AnyAsync(ci => !ci.IsDeleted && variantIds.Contains(ci.VariantId), cancellationToken);

                if (hasCartItems)
                {
                    return Result<DeleteProductResponseModel>.ValidationError(
                        "This product is referenced in active customer carts and cannot be deleted. Archive it instead.");
                }
            }

            var nowUtc = DateTime.UtcNow;
            product.IsDeleted = true;
            product.IsActive = false;
            product.DeletedAt = nowUtc;
            product.DeletedBy = actingUserId > 0 ? actingUserId : null;
            product.UpdatedAt = nowUtc;

            var variants = await _database.TblProductVariants
                .Where(v => v.ProductId == product.ProductId && !v.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var variant in variants)
            {
                variant.IsDeleted = true;
                variant.DeletedAt = nowUtc;
                variant.DeletedBy = actingUserId > 0 ? actingUserId : null;
                variant.UpdatedAt = nowUtc;
            }

            var images = await _database.TblProductImages
                .Where(img => img.ProductId == product.ProductId && !img.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var img in images)
            {
                img.IsDeleted = true;
                img.DeletedAt = nowUtc;
                img.DeletedBy = actingUserId > 0 ? actingUserId : null;
            }

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] DeleteAsync => Product deleted safely. ProductId={ProductId}",
                product.ProductId);

            return Result<DeleteProductResponseModel>.Success(
                new DeleteProductResponseModel { ProductId = product.ProductId, IsDeleted = true },
                "Product deleted successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] DeleteAsync => Failed to delete product. ProductId={ProductId}",
                request.ProductId);
            return Result<DeleteProductResponseModel>.SystemError("Could not delete product.");
        }
    }

    private static ProductResponseModel MapProduct(TblProduct product)
    {
        return new ProductResponseModel
        {
            ProductId = product.ProductId,
            CategoryId = product.CategoryId,
            ProductName = product.ProductName,
            ProductCode = product.ProductCode,
            Description = product.Description,
            BasePrice = product.BasePrice,
            IsActive = product.IsActive,
            IsArchived = product.IsArchived,
            ArchivedAt = product.ArchivedAt,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }

    private sealed class ProductSummaryRecord
    {
        public int TotalProducts { get; set; }
        public int ActiveProducts { get; set; }
        public int LowStockProducts { get; set; }
        public int ArchivedProducts { get; set; }
    }

    private sealed class ProductListRecord
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ProductCode { get; set; }
        public string? Description { get; set; }
        public decimal BasePrice { get; set; }
        public bool IsActive { get; set; }
        public bool IsArchived { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? PrimaryImageUrl { get; set; }
        public int VariantCount { get; set; }
        public int TotalStock { get; set; }
        public int TotalReserved { get; set; }
        public decimal? MinVariantPrice { get; set; }
        public decimal? MaxVariantPrice { get; set; }
        public bool HasOrderHistory { get; set; }
        public int TotalCount { get; set; }
    }
}
