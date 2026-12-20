using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Cart;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Cart;

public interface ICustomerCartService
{
    Task<Result<GetCartResponseModel>> GetCartAsync(int userId, CancellationToken cancellationToken = default);

    Task<Result<AddToCartResponseModel>> AddToCartAsync(
        int userId,
        AddToCartRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<UpdateCartItemResponseModel>> UpdateCartItemAsync(
        int userId,
        UpdateCartItemRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<RemoveCartItemResponseModel>> RemoveCartItemAsync(
        int userId,
        int cartItemId,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerCartService : ICustomerCartService
{
    private readonly AppDbContext _database;
    private readonly ILogger<CustomerCartService> _logger;

    public CustomerCartService(AppDbContext database, ILogger<CustomerCartService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<GetCartResponseModel>> GetCartAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCartResponseModel>.UnauthorizedError("Please sign in to view your cart.");
            }

            var cart = await _database.TblCarts
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken);

            if (cart is null)
            {
                return Result<GetCartResponseModel>.Success(new GetCartResponseModel(), "Your cart is empty.");
            }

            var items = await _database.TblCartItems
                .AsNoTracking()
                .Where(i => i.CartId == cart.CartId && !i.IsDeleted)
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync(cancellationToken);

            if (items.Count == 0)
            {
                return Result<GetCartResponseModel>.Success(
                    new GetCartResponseModel { CartId = cart.CartId },
                    "Your cart is empty.");
            }

            var variantIds = items.Select(i => i.VariantId).Distinct().ToList();
            var variants = await _database.TblProductVariants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.VariantId) && !v.IsDeleted)
                .ToListAsync(cancellationToken);

            var productIds = variants.Select(v => v.ProductId).Distinct().ToList();
            var products = await _database.TblProducts
                .AsNoTracking()
                .Where(p => productIds.Contains(p.ProductId) && !p.IsDeleted && p.IsActive)
                .ToListAsync(cancellationToken);

            var colors = await _database.TblColors.AsNoTracking().Where(c => !c.IsDeleted).ToListAsync(cancellationToken);
            var sizes = await _database.TblSizes.AsNoTracking().Where(s => !s.IsDeleted).ToListAsync(cancellationToken);
            var images = await _database.TblProductImages
                .AsNoTracking()
                .Where(i => !i.IsDeleted && productIds.Contains(i.ProductId))
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .ToListAsync(cancellationToken);

            var variantMap = variants.ToDictionary(v => v.VariantId);
            var productMap = products.ToDictionary(p => p.ProductId);
            var colorMap = colors.ToDictionary(c => c.ColorId);
            var sizeMap = sizes.ToDictionary(s => s.SizeId);
            var imageMap = images.GroupBy(i => i.ProductId).ToDictionary(g => g.Key, g => g.First().ImageUrl);

            var mappedItems = new List<CustomerCartItemModel>();
            foreach (var item in items)
            {
                if (!variantMap.TryGetValue(item.VariantId, out var variant)
                    || !productMap.TryGetValue(variant.ProductId, out var product))
                {
                    continue;
                }

                var unitPrice = variant.Price > 0 ? variant.Price : product.BasePrice;
                var availableStock = Math.Max(0, variant.StockQuantity - variant.ReservedQuantity);
                var color = colorMap.GetValueOrDefault(variant.ColorId);
                var size = sizeMap.GetValueOrDefault(variant.SizeId);
                imageMap.TryGetValue(product.ProductId, out var imageUrl);

                mappedItems.Add(new CustomerCartItemModel
                {
                    CartItemId = item.CartItemId,
                    ProductId = product.ProductId,
                    VariantId = variant.VariantId,
                    ProductName = product.ProductName,
                    ColorName = color?.ColorName ?? string.Empty,
                    ColorCode = color?.ColorCode,
                    SizeName = size?.SizeName ?? string.Empty,
                    ImageUrl = imageUrl,
                    UnitPrice = unitPrice,
                    Quantity = item.Quantity,
                    AvailableStock = availableStock,
                    Subtotal = unitPrice * item.Quantity
                });
            }

            return Result<GetCartResponseModel>.Success(
                new GetCartResponseModel
                {
                    CartId = cart.CartId,
                    Items = mappedItems,
                    Subtotal = mappedItems.Sum(i => i.Subtotal),
                    TotalItems = mappedItems.Sum(i => i.Quantity)
                },
                "Cart loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetCartAsync => Failed loading cart for UserId={UserId}", userId);
            return Result<GetCartResponseModel>.SystemError("Unable to load your shopping cart right now.");
        }
    }

    public async Task<Result<AddToCartResponseModel>> AddToCartAsync(
        int userId,
        AddToCartRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<AddToCartResponseModel>.UnauthorizedError("Please sign in to add items to your cart.");
            }

            if (request is null || request.VariantId <= 0 || request.Quantity <= 0)
            {
                return Result<AddToCartResponseModel>.ValidationError("Please select a valid product variant and quantity.");
            }

            var variant = await _database.TblProductVariants
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VariantId == request.VariantId && !v.IsDeleted, cancellationToken);

            if (variant is null)
            {
                return Result<AddToCartResponseModel>.NotFoundError("Selected product variant was not found.");
            }

            var product = await _database.TblProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.ProductId == variant.ProductId && p.IsActive && !p.IsDeleted && !p.IsArchived,
                    cancellationToken);

            if (product is null)
            {
                return Result<AddToCartResponseModel>.NotFoundError("This product is no longer available.");
            }

            var availableStock = Math.Max(0, variant.StockQuantity - variant.ReservedQuantity);
            if (availableStock <= 0)
            {
                return Result<AddToCartResponseModel>.ValidationError("This variant is currently out of stock.");
            }

            var cart = await _database.TblCarts
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken);

            if (cart is null)
            {
                cart = new TblCart
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                _database.TblCarts.Add(cart);
                await _database.SaveChangesAsync(cancellationToken);
            }

            var existingItem = await _database.TblCartItems
                .FirstOrDefaultAsync(
                    i => i.CartId == cart.CartId && i.VariantId == request.VariantId && !i.IsDeleted,
                    cancellationToken);

            var targetQuantity = (existingItem?.Quantity ?? 0) + request.Quantity;
            if (targetQuantity > availableStock)
            {
                return Result<AddToCartResponseModel>.ValidationError(
                    $"Only {availableStock} item(s) available in stock.");
            }

            if (existingItem is null)
            {
                existingItem = new TblCartItem
                {
                    CartId = cart.CartId,
                    VariantId = request.VariantId,
                    Quantity = request.Quantity,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };
                _database.TblCartItems.Add(existingItem);
            }
            else
            {
                existingItem.Quantity = targetQuantity;
                existingItem.UpdatedAt = DateTime.UtcNow;
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            var totalItems = await _database.TblCartItems
                .AsNoTracking()
                .Where(i => i.CartId == cart.CartId && !i.IsDeleted)
                .SumAsync(i => i.Quantity, cancellationToken);

            return Result<AddToCartResponseModel>.Success(
                new AddToCartResponseModel
                {
                    CartItemId = existingItem.CartItemId,
                    TotalItems = totalItems
                },
                "Added to your bag!");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] AddToCartAsync => Failed adding item to cart for UserId={UserId}", userId);
            return Result<AddToCartResponseModel>.SystemError("Could not add item to your bag.");
        }
    }

    public async Task<Result<UpdateCartItemResponseModel>> UpdateCartItemAsync(
        int userId,
        UpdateCartItemRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<UpdateCartItemResponseModel>.UnauthorizedError("Please sign in to update your cart.");
            }

            if (request is null || request.CartItemId <= 0 || request.Quantity <= 0)
            {
                return Result<UpdateCartItemResponseModel>.ValidationError("Quantity must be at least 1.");
            }

            var cart = await _database.TblCarts
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken);

            if (cart is null)
            {
                return Result<UpdateCartItemResponseModel>.NotFoundError("Shopping cart not found.");
            }

            var item = await _database.TblCartItems
                .FirstOrDefaultAsync(
                    i => i.CartItemId == request.CartItemId && i.CartId == cart.CartId && !i.IsDeleted,
                    cancellationToken);

            if (item is null)
            {
                return Result<UpdateCartItemResponseModel>.NotFoundError("Cart item not found.");
            }

            var variant = await _database.TblProductVariants
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.VariantId == item.VariantId && !v.IsDeleted, cancellationToken);

            if (variant is null)
            {
                return Result<UpdateCartItemResponseModel>.NotFoundError("Product variant is no longer available.");
            }

            var availableStock = Math.Max(0, variant.StockQuantity - variant.ReservedQuantity);
            if (request.Quantity > availableStock)
            {
                return Result<UpdateCartItemResponseModel>.ValidationError(
                    $"Only {availableStock} item(s) available in stock.");
            }

            item.Quantity = request.Quantity;
            item.UpdatedAt = DateTime.UtcNow;
            await _database.SaveChangesAsync(cancellationToken);

            var product = await _database.TblProducts
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ProductId == variant.ProductId, cancellationToken);

            var unitPrice = variant.Price > 0 ? variant.Price : (product?.BasePrice ?? 0);

            return Result<UpdateCartItemResponseModel>.Success(
                new UpdateCartItemResponseModel
                {
                    CartItemId = item.CartItemId,
                    Quantity = item.Quantity,
                    Subtotal = unitPrice * item.Quantity
                },
                "Cart updated.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] UpdateCartItemAsync => Failed updating cart item for UserId={UserId}", userId);
            return Result<UpdateCartItemResponseModel>.SystemError("Could not update cart quantity.");
        }
    }

    public async Task<Result<RemoveCartItemResponseModel>> RemoveCartItemAsync(
        int userId,
        int cartItemId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<RemoveCartItemResponseModel>.UnauthorizedError("Please sign in to update your cart.");
            }

            var cart = await _database.TblCarts
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted, cancellationToken);

            if (cart is null)
            {
                return Result<RemoveCartItemResponseModel>.NotFoundError("Shopping cart not found.");
            }

            var item = await _database.TblCartItems
                .FirstOrDefaultAsync(
                    i => i.CartItemId == cartItemId && i.CartId == cart.CartId && !i.IsDeleted,
                    cancellationToken);

            if (item is null)
            {
                return Result<RemoveCartItemResponseModel>.NotFoundError("Cart item not found.");
            }

            item.IsDeleted = true;
            item.DeletedAt = DateTime.UtcNow;
            item.DeletedBy = userId;
            await _database.SaveChangesAsync(cancellationToken);

            return Result<RemoveCartItemResponseModel>.Success(
                new RemoveCartItemResponseModel { IsRemoved = true },
                "Item removed from your bag.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] RemoveCartItemAsync => Failed removing cart item for UserId={UserId}", userId);
            return Result<RemoveCartItemResponseModel>.SystemError("Could not remove item from your bag.");
        }
    }
}
