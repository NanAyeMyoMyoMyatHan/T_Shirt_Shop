using T_Shirt_Shop_Domain.Features.Admin.Color;
using T_Shirt_Shop_Domain.Features.Admin.Inventory;
using T_Shirt_Shop_Domain.Features.Admin.Product;
using T_Shirt_Shop_Domain.Features.Admin.ProductVariant;
using T_Shirt_Shop_Model.Features.Colors;
using T_Shirt_Shop_Model.Features.Inventory;
using T_Shirt_Shop_Model.Features.Products;
using T_Shirt_Shop_Model.Features.ProductVariants;
using T_Shirt_Shop_Shared;
using Xunit;

namespace T_Shirt_Shop_Domain_Test;

public sealed class ProductManagementTests
{
    [Fact]
    public void ProductValidationPolicy_ValidatesProductCodeAndVariants()
    {
        var policy = new ProductValidationPolicy();

        Assert.False(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "",
            ProductCode = "EVD-001",
            BasePrice = 15000
        }).IsSuccess);

        Assert.False(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "Boxy Tee",
            ProductCode = "EVD 001",
            BasePrice = 15000
        }).IsSuccess);

        Assert.False(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "Boxy Tee",
            ProductCode = "EVD-001",
            BasePrice = -100
        }).IsSuccess);

        // Duplicate color-size combination rejected
        Assert.False(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "Boxy Tee",
            ProductCode = "EVD-001",
            BasePrice = 15000,
            Variants = new[]
            {
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 1, Sku = "EVD-BLK-S", Price = 15000, StockQuantity = 5 },
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 1, Sku = "EVD-BLK-S2", Price = 15000, StockQuantity = 5 }
            }
        }).IsSuccess);

        // Duplicate SKU rejected
        Assert.False(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "Boxy Tee",
            ProductCode = "EVD-001",
            BasePrice = 15000,
            Variants = new[]
            {
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 1, Sku = "EVD-BLK-S", Price = 15000, StockQuantity = 5 },
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 2, Sku = "evd-blk-s", Price = 15000, StockQuantity = 5 }
            }
        }).IsSuccess);

        Assert.True(policy.ValidateCreate(new CreateProductRequestModel
        {
            ProductName = "Boxy Tee",
            ProductCode = "EVD-001",
            BasePrice = 15000,
            Variants = new[]
            {
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 1, Sku = "EVD-BLK-S", Price = 15000, StockQuantity = 5 },
                new CreateProductVariantInputModel { ColorId = 1, SizeId = 2, Sku = "EVD-BLK-M", Price = 15000, StockQuantity = 10 }
            }
        }).IsSuccess);
    }

    [Fact]
    public void ColorValidationPolicy_ValidatesNameAndHexCode()
    {
        var policy = new ColorValidationPolicy();

        Assert.False(policy.ValidateCreate(new CreateColorRequestModel { ColorName = "မြန်မာ", ColorCode = "#FFFFFF" }).IsSuccess);
        Assert.False(policy.ValidateCreate(new CreateColorRequestModel { ColorName = "Olive", ColorCode = "879078" }).IsSuccess);
        Assert.True(policy.ValidateCreate(new CreateColorRequestModel { ColorName = "Muted Olive", ColorCode = "#879078" }).IsSuccess);
        Assert.Equal("#879078", ColorValidationPolicy.NormalizeColorCode(" #879078 "));
    }

    [Fact]
    public void ProductVariantValidationPolicy_ValidatesSkuPriceAndStock()
    {
        var policy = new ProductVariantValidationPolicy();

        Assert.False(policy.ValidateCreate(new CreateProductVariantRequestModel
        {
            ProductId = 1,
            ColorId = 1,
            SizeId = 1,
            Sku = "BAD SKU",
            Price = 1000,
            StockQuantity = 5
        }).IsSuccess);

        Assert.False(policy.ValidateCreate(new CreateProductVariantRequestModel
        {
            ProductId = 1,
            ColorId = 1,
            SizeId = 1,
            Sku = "EVD-001-S",
            Price = 1000,
            StockQuantity = -1
        }).IsSuccess);

        Assert.True(policy.ValidateCreate(new CreateProductVariantRequestModel
        {
            ProductId = 1,
            ColorId = 1,
            SizeId = 1,
            Sku = "EVD-001-S",
            Price = 15000,
            StockQuantity = 10
        }).IsSuccess);
    }

    [Fact]
    public void InventoryValidationPolicy_RequiresReasonAndValidQuantities()
    {
        var policy = new InventoryValidationPolicy();

        Assert.False(policy.ValidateAdjustStock(new AdjustStockRequestModel
        {
            VariantId = 1,
            AdjustmentType = StockAdjustmentType.None,
            Quantity = 5,
            Reason = "Restock"
        }).IsSuccess);

        Assert.False(policy.ValidateAdjustStock(new AdjustStockRequestModel
        {
            VariantId = 1,
            AdjustmentType = StockAdjustmentType.StockIn,
            Quantity = 0,
            Reason = "Restock"
        }).IsSuccess);

        Assert.False(policy.ValidateAdjustStock(new AdjustStockRequestModel
        {
            VariantId = 1,
            AdjustmentType = StockAdjustmentType.StockIn,
            Quantity = 10,
            Reason = "   "
        }).IsSuccess);

        Assert.True(policy.ValidateAdjustStock(new AdjustStockRequestModel
        {
            VariantId = 1,
            AdjustmentType = StockAdjustmentType.SetActualStock,
            Quantity = 0,
            Reason = "Cycle count zeroed"
        }).IsSuccess);

        Assert.True(policy.ValidateAdjustStock(new AdjustStockRequestModel
        {
            VariantId = 1,
            AdjustmentType = StockAdjustmentType.StockIn,
            Quantity = 20,
            Reason = "New inventory received"
        }).IsSuccess);
    }

    [Fact]
    public void ColorNameHelper_ResolvesClosestColorNameFromHex()
    {
        Assert.Equal("Muted Olive", ColorNameHelper.ResolveClosestColorName("#879078"));
        Assert.Equal("Charcoal", ColorNameHelper.ResolveClosestColorName("#292A26"));
        Assert.Equal("White", ColorNameHelper.ResolveClosestColorName("#FFFFFF"));
        Assert.Equal("Black", ColorNameHelper.ResolveClosestColorName("#000000"));
    }
}
