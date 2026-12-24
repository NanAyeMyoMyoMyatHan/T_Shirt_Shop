using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Catalog;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Catalog;

public interface ICustomerCatalogService
{
    Task<Result<GetCustomerProductsResponseModel>> GetProductsAsync(
        GetCustomerProductsRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerProductDetailResponseModel>> GetProductDetailAsync(
        int productId,
        CancellationToken cancellationToken = default);

    Task<Result<GetBestSellingProductsResponseModel>> GetBestSellingProductsAsync(
        GetBestSellingProductsRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerCatalogService : ICustomerCatalogService
{
    public const int NewArrivalWindowDays = 3;

    private readonly AppDbContext _database;
    private readonly CustomerCatalogValidationPolicy _validationPolicy;
    private readonly ILogger<CustomerCatalogService> _logger;

    public CustomerCatalogService(
        AppDbContext database,
        CustomerCatalogValidationPolicy validationPolicy,
        ILogger<CustomerCatalogService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetCustomerProductsResponseModel>> GetProductsAsync(
        GetCustomerProductsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request ??= new GetCustomerProductsRequestModel();

            _logger.LogInformation(
                "[Customer_Domain] GetProductsAsync => Loading customer catalog products. PageNo={PageNo} PageSize={PageSize} CategoryId={CategoryId}",
                request.PageNo,
                request.PageSize,
                request.CategoryId);

            var validationResult = _validationPolicy.ValidateGetProducts(request);
            if (!validationResult.IsSuccess)
            {
                _logger.LogWarning(
                    "[Customer_Domain] GetProductsAsync => Catalog filter validation failed. Message={Message}",
                    validationResult.Message);
                return Result<GetCustomerProductsResponseModel>.ValidationError(validationResult.Message);
            }

            var pageNo = request.PageNo.NormalizePageNo();
            var pageSize = request.PageSize.NormalizePageSize();

            var products = await _database.TblProducts
                .AsNoTracking()
                .Where(p => p.IsActive && !p.IsDeleted && !p.IsArchived)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync(cancellationToken);

            var productIds = products.Select(p => p.ProductId).ToList();

            var variants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => !v.IsDeleted && productIds.Contains(v.ProductId))
                .ToListAsync(cancellationToken);

            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => !i.IsDeleted && productIds.Contains(i.ProductId))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var categories = await _database.TblCategories
                .AsNoTracking()
                .Where(c => c.IsActive && !c.IsDeleted)
                .OrderBy(c => c.CategoryId)
                .ToListAsync(cancellationToken);

            var colors = await _database.TblColors
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.ColorName)
                .ToListAsync(cancellationToken);

            var sizes = await _database.TblSizes
                .AsNoTracking()
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.SizeId)
                .ToListAsync(cancellationToken);

            var categoryLookup = categories.ToDictionary(c => c.CategoryId);
            var colorLookup = colors.ToDictionary(c => c.ColorId);
            var sizeLookup = sizes.ToDictionary(s => s.SizeId);

            var summaries = BuildProductSummaries(products, variants, images, categoryLookup, colorLookup, sizeLookup);
            var totalCatalogCount = summaries.Count;
            var categoryProductCounts = summaries
                .Where(p => p.CategoryId.HasValue)
                .GroupBy(p => p.CategoryId!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            IEnumerable<CustomerProductSummaryModel> filtered = summaries;

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                filtered = filtered.Where(p =>
                    p.ProductName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (p.Description != null && p.Description.Contains(term, StringComparison.OrdinalIgnoreCase))
                    || (p.ProductCode != null && p.ProductCode.Contains(term, StringComparison.OrdinalIgnoreCase))
                    || (p.CategoryName != null && p.CategoryName.Contains(term, StringComparison.OrdinalIgnoreCase)));
            }

            if (request.CategoryId.HasValue && request.CategoryId.Value > 0)
            {
                filtered = filtered.Where(p => p.CategoryId == request.CategoryId.Value);
            }

            if (request.ColorId.HasValue && request.ColorId.Value > 0)
            {
                filtered = filtered.Where(p => p.Colors.Any(c => c.ColorId == request.ColorId.Value));
            }

            if (request.SizeId.HasValue && request.SizeId.Value > 0)
            {
                filtered = filtered.Where(p => p.Sizes.Any(s => s.SizeId == request.SizeId.Value));
            }

            if (request.MinPrice.HasValue && request.MinPrice.Value > 0)
            {
                filtered = filtered.Where(p => p.MinPrice >= request.MinPrice.Value);
            }

            if (request.MaxPrice.HasValue && request.MaxPrice.Value > 0)
            {
                filtered = filtered.Where(p => p.MinPrice <= request.MaxPrice.Value);
            }

            if (request.InStockOnly == true)
            {
                filtered = filtered.Where(p => p.IsInStock);
            }

            filtered = (request.SortBy?.Trim() ?? string.Empty).ToLowerInvariant() switch
            {
                "price_asc" => filtered.OrderBy(p => p.MinPrice).ThenBy(p => p.ProductName),
                "price_desc" => filtered.OrderByDescending(p => p.MinPrice).ThenBy(p => p.ProductName),
                "name_asc" => filtered.OrderBy(p => p.ProductName),
                "name_desc" => filtered.OrderByDescending(p => p.ProductName),
                "newest" => filtered,
                _ => filtered
            };

            var filteredList = filtered.ToList();
            var totalCount = filteredList.Count;
            var effectivePageNo = pageNo.ClampPageNo(totalCount, pageSize);
            var paged = filteredList
                .Skip(effectivePageNo.GetPageOffset(pageSize))
                .Take(pageSize)
                .ToList();

            _logger.LogInformation(
                "[Customer_Domain] GetProductsAsync => Loaded customer catalog products. ReturnedCount={ReturnedCount} TotalCount={TotalCount}",
                paged.Count,
                totalCount);

            return Result<GetCustomerProductsResponseModel>.Success(
                new GetCustomerProductsResponseModel
                {
                    Products = paged,
                    AvailableCategories = categories.Select(c => new CustomerCategoryOptionModel
                    {
                        CategoryId = c.CategoryId,
                        CategoryName = c.CategoryName,
                        ProductCount = categoryProductCounts.GetValueOrDefault(c.CategoryId)
                    }).ToList(),
                    AvailableColors = colors.Select(c => new CustomerColorOptionModel
                    {
                        ColorId = c.ColorId,
                        ColorName = c.ColorName,
                        ColorCode = c.ColorCode
                    }).ToList(),
                    AvailableSizes = sizes.Select(s => new CustomerSizeOptionModel
                    {
                        SizeId = s.SizeId,
                        SizeName = s.SizeName
                    }).ToList(),
                    TotalCount = totalCount,
                    TotalCatalogCount = totalCatalogCount,
                    PageNo = effectivePageNo,
                    PageSize = pageSize
                },
                "Products loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetProductsAsync => Failed loading products.");
            return Result<GetCustomerProductsResponseModel>.SystemError("Unable to load products right now.");
        }
    }

    public async Task<Result<GetCustomerProductDetailResponseModel>> GetProductDetailAsync(
        int productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (productId <= 0)
            {
                return Result<GetCustomerProductDetailResponseModel>.ValidationError("Invalid product identifier.");
            }

            var product = await _database.TblProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.ProductId == productId && p.IsActive && !p.IsDeleted && !p.IsArchived,
                    cancellationToken);

            if (product is null)
            {
                return Result<GetCustomerProductDetailResponseModel>.NotFoundError("Product not found.");
            }

            var variants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => v.ProductId == productId && !v.IsDeleted)
                .ToListAsync(cancellationToken);

            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => i.ProductId == productId && !i.IsDeleted)
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var colors = await _database.TblColors
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .ToListAsync(cancellationToken);

            var sizes = await _database.TblSizes
                .AsNoTracking()
                .Where(s => !s.IsDeleted)
                .ToListAsync(cancellationToken);

            var categories = await _database.TblCategories
                .AsNoTracking()
                .Where(c => c.IsActive && !c.IsDeleted)
                .ToListAsync(cancellationToken);

            var categoryLookup = categories.ToDictionary(c => c.CategoryId);
            var colorLookup = colors.ToDictionary(c => c.ColorId);
            var sizeLookup = sizes.ToDictionary(s => s.SizeId);

            var mappedVariants = variants
                .Where(v => colorLookup.ContainsKey(v.ColorId) && sizeLookup.ContainsKey(v.SizeId))
                .Select(v => new CustomerProductVariantModel
                {
                    VariantId = v.VariantId,
                    ColorId = v.ColorId,
                    ColorName = colorLookup[v.ColorId].ColorName,
                    ColorCode = colorLookup[v.ColorId].ColorCode,
                    SizeId = v.SizeId,
                    SizeName = sizeLookup[v.SizeId].SizeName,
                    Sku = v.Sku,
                    Price = v.Price > 0 ? v.Price : product.BasePrice,
                    AvailableStock = Math.Max(0, v.StockQuantity - v.ReservedQuantity)
                })
                .ToList();

            var productColors = mappedVariants
                .GroupBy(v => v.ColorId)
                .Select(g => new CustomerColorOptionModel
                {
                    ColorId = g.Key,
                    ColorName = g.First().ColorName,
                    ColorCode = g.First().ColorCode
                })
                .ToList();

            var productSizes = mappedVariants
                .GroupBy(v => v.SizeId)
                .OrderBy(g => g.Key)
                .Select(g => new CustomerSizeOptionModel
                {
                    SizeId = g.Key,
                    SizeName = g.First().SizeName
                })
                .ToList();

            var relatedEntities = await _database.TblProducts
                .AsNoTracking()
                .Where(p => p.ProductId != productId && p.IsActive && !p.IsDeleted && !p.IsArchived)
                .OrderByDescending(p => p.CreatedAt)
                .Take(4)
                .ToListAsync(cancellationToken);

            var relatedIds = relatedEntities.Select(p => p.ProductId).ToList();
            var relatedVariants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => !v.IsDeleted && relatedIds.Contains(v.ProductId))
                .ToListAsync(cancellationToken);
            var relatedImages = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => !i.IsDeleted && relatedIds.Contains(i.ProductId))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var relatedProducts = BuildProductSummaries(
                relatedEntities,
                relatedVariants,
                relatedImages,
                categoryLookup,
                colorLookup,
                sizeLookup);

            return Result<GetCustomerProductDetailResponseModel>.Success(
                new GetCustomerProductDetailResponseModel
                {
                    Product = new CustomerProductDetailModel
                    {
                        ProductId = product.ProductId,
                        ProductName = product.ProductName,
                        ProductCode = product.ProductCode,
                        Description = product.Description,
                        BasePrice = product.BasePrice,
                        Images = images.Select(i => new CustomerProductImageModel
                        {
                            ImageId = i.ImageId,
                            ImageUrl = i.ImageUrl,
                            IsPrimary = i.IsPrimary,
                            DisplayOrder = i.DisplayOrder
                        }).ToList(),
                        Variants = mappedVariants,
                        Colors = productColors,
                        Sizes = productSizes
                    },
                    RelatedProducts = relatedProducts
                },
                "Product details loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetProductDetailAsync => Failed loading product {ProductId}", productId);
            return Result<GetCustomerProductDetailResponseModel>.SystemError("Unable to load product details right now.");
        }
    }

    public async Task<Result<GetBestSellingProductsResponseModel>> GetBestSellingProductsAsync(
        GetBestSellingProductsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var topCount = Math.Clamp(request?.TopCount ?? 4, 1, 20);

            _logger.LogInformation(
                "[Customer_Domain] GetBestSellingProductsAsync => Loading top best-selling products. TopCount={TopCount}",
                topCount);

            var ranked = await _database.Database
                .SqlQuery<BestSellingProductRankRecord>($"EXEC dbo.sp_GetTopBestSellingProducts @TopCount = {topCount}")
                .ToListAsync(cancellationToken);

            if (ranked.Count == 0)
            {
                return Result<GetBestSellingProductsResponseModel>.Success(
                    new GetBestSellingProductsResponseModel(),
                    "No sales records found yet.");
            }

            var productIds = ranked.Select(r => r.ProductId).ToList();
            var soldLookup = ranked.ToDictionary(r => r.ProductId, r => r.TotalSoldQuantity);

            var products = await _database.TblProducts
                .AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId) && p.IsActive && !p.IsDeleted && !p.IsArchived)
                .ToListAsync(cancellationToken);

            var variants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => !v.IsDeleted && productIds.Contains(v.ProductId))
                .ToListAsync(cancellationToken);

            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => !i.IsDeleted && productIds.Contains(i.ProductId))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var categories = await _database.TblCategories
                .AsNoTracking()
                .Where(c => c.IsActive && !c.IsDeleted)
                .ToListAsync(cancellationToken);

            var colors = await _database.TblColors
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .ToListAsync(cancellationToken);

            var sizes = await _database.TblSizes
                .AsNoTracking()
                .Where(s => !s.IsDeleted)
                .ToListAsync(cancellationToken);

            var productById = products.ToDictionary(p => p.ProductId);
            var orderedProducts = productIds
                .Where(productById.ContainsKey)
                .Select(id => productById[id])
                .ToList();

            var summaries = BuildProductSummaries(
                orderedProducts,
                variants,
                images,
                categories.ToDictionary(c => c.CategoryId),
                colors.ToDictionary(c => c.ColorId),
                sizes.ToDictionary(s => s.SizeId));

            foreach (var summary in summaries)
            {
                summary.TotalSoldQuantity = soldLookup.GetValueOrDefault(summary.ProductId);
            }

            _logger.LogInformation(
                "[Customer_Domain] GetBestSellingProductsAsync => Loaded best-selling products. ReturnedCount={ReturnedCount}",
                summaries.Count);

            return Result<GetBestSellingProductsResponseModel>.Success(
                new GetBestSellingProductsResponseModel
                {
                    Products = summaries
                },
                "Best-selling products loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetBestSellingProductsAsync => Failed loading best-selling products.");
            return Result<GetBestSellingProductsResponseModel>.SystemError("Unable to load best-selling products right now.");
        }
    }

    private sealed class BestSellingProductRankRecord
    {
        public int ProductId { get; set; }

        public int TotalSoldQuantity { get; set; }
    }

    public static bool IsWithinNewArrivalWindow(DateTime createdAtUtc, DateTime referenceUtc)
    {
        return createdAtUtc >= referenceUtc.AddDays(-NewArrivalWindowDays);
    }

    private static List<CustomerProductSummaryModel> BuildProductSummaries(
        List<TblProduct> products,
        List<TblProductVariant> variants,
        List<TblProductImage> images,
        Dictionary<int, TblCategory> categoryLookup,
        Dictionary<int, TblColor> colorLookup,
        Dictionary<int, TblSize> sizeLookup)
    {
        var variantsByProduct = variants.GroupBy(v => v.ProductId).ToDictionary(g => g.Key, g => g.ToList());
        var imagesByProduct = images.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.ToList());
        var nowUtc = DateTime.UtcNow;

        var result = new List<CustomerProductSummaryModel>(products.Count);

        foreach (var product in products)
        {
            variantsByProduct.TryGetValue(product.ProductId, out var productVariants);
            productVariants ??= new List<TblProductVariant>();

            imagesByProduct.TryGetValue(product.ProductId, out var productImages);
            var primaryImage = productImages?.FirstOrDefault()?.ImageUrl;

            var prices = productVariants.Select(v => v.Price > 0 ? v.Price : product.BasePrice).ToList();
            var minPrice = prices.Count > 0 ? prices.Min() : product.BasePrice;
            var maxPrice = prices.Count > 0 ? prices.Max() : product.BasePrice;
            var totalStock = productVariants.Sum(v => Math.Max(0, v.StockQuantity - v.ReservedQuantity));

            var productColors = productVariants
                .Select(v => v.ColorId)
                .Distinct()
                .Where(colorLookup.ContainsKey)
                .Select(cid => new CustomerColorOptionModel
                {
                    ColorId = cid,
                    ColorName = colorLookup[cid].ColorName,
                    ColorCode = colorLookup[cid].ColorCode
                })
                .ToList();

            var productSizes = productVariants
                .Select(v => v.SizeId)
                .Distinct()
                .OrderBy(sid => sid)
                .Where(sizeLookup.ContainsKey)
                .Select(sid => new CustomerSizeOptionModel
                {
                    SizeId = sid,
                    SizeName = sizeLookup[sid].SizeName
                })
                .ToList();

            result.Add(new CustomerProductSummaryModel
            {
                ProductId = product.ProductId,
                CategoryId = product.CategoryId,
                CategoryName = product.CategoryId.HasValue && categoryLookup.TryGetValue(product.CategoryId.Value, out var cat)
                    ? cat.CategoryName
                    : null,
                ProductName = product.ProductName,
                ProductCode = product.ProductCode,
                Description = product.Description,
                BasePrice = product.BasePrice,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                PrimaryImageUrl = primaryImage,
                IsNewArrival = IsWithinNewArrivalWindow(product.CreatedAt, nowUtc),
                IsInStock = totalStock > 0,
                TotalAvailableStock = totalStock,
                Colors = productColors,
                Sizes = productSizes
            });
        }

        return result;
    }
}
