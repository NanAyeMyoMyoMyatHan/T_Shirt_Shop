using Customer_Domain.Features.Customer.Catalog;
using Customer_Model.Features.Catalog;
using T_Shirt_Shop_Shared;
using Xunit;

namespace Customer_Domain_Test;

public sealed class CustomerCatalogTests
{
    [Fact]
    public void ValidateGetProducts_AcceptsNullDefaultAndValidFilterRequests()
    {
        var policy = new CustomerCatalogValidationPolicy();

        Assert.True(policy.ValidateGetProducts(null).IsSuccess);
        Assert.True(policy.ValidateGetProducts(new GetCustomerProductsRequestModel()).IsSuccess);

        var fullFilterRequest = new GetCustomerProductsRequestModel
        {
            Search = "oversized",
            CategoryId = 2,
            ColorId = 1,
            SizeId = 3,
            MinPrice = 15000,
            MaxPrice = 35000,
            InStockOnly = true,
            SortBy = "name_desc",
            PageNo = 2,
            PageSize = DevCode.DefaultShopPageSize
        };
        Assert.True(policy.ValidateGetProducts(fullFilterRequest).IsSuccess);

        var newestSortRequest = new GetCustomerProductsRequestModel
        {
            SortBy = "newest",
            PageNo = 1,
            PageSize = 50
        };
        Assert.True(policy.ValidateGetProducts(newestSortRequest).IsSuccess);
    }

    [Fact]
    public void ValidateGetProducts_RejectsInvalidPricesIdsSortAndPagination()
    {
        var policy = new CustomerCatalogValidationPolicy();

        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { CategoryId = 0 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { ColorId = -1 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { SizeId = 0 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { MinPrice = -500 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { MaxPrice = -100 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { MinPrice = 30000, MaxPrice = 20000 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { PageNo = 0 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { PageSize = 15 }).IsSuccess);
        Assert.False(policy.ValidateGetProducts(new GetCustomerProductsRequestModel { SortBy = "unknown_sort" }).IsSuccess);
    }

    [Fact]
    public void DevCodePaginationHelpers_ComputeExpectedRangesAndVisiblePages()
    {
        Assert.Equal(8, DevCode.DefaultShopPageSize);
        Assert.True(DevCode.DefaultShopPageSize.IsValidPageSize());
        Assert.Equal(1, 1.GetStartItemNumber(8, 20));
        Assert.Equal(8, 1.GetEndItemNumber(8, 20));
        Assert.Equal(17, 3.GetStartItemNumber(8, 20));
        Assert.Equal(20, 3.GetEndItemNumber(8, 20));
        Assert.Equal(3, 20.GetTotalPages(8));

        var visible = 5.GetVisiblePageNumbers(totalCount: 200, pageSize: 20);
        Assert.Equal(new[] { 3, 4, 5, 6, 7 }, visible);
    }

    [Fact]
    public void IsWithinNewArrivalWindow_ReturnsTrueOnlyForProductsAddedWithin3Days()
    {
        var now = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);

        Assert.Equal(3, CustomerCatalogService.NewArrivalWindowDays);
        Assert.True(CustomerCatalogService.IsWithinNewArrivalWindow(now.AddHours(-12), now));
        Assert.True(CustomerCatalogService.IsWithinNewArrivalWindow(now.AddDays(-3), now));
        Assert.False(CustomerCatalogService.IsWithinNewArrivalWindow(now.AddDays(-3).AddSeconds(-1), now));
        Assert.False(CustomerCatalogService.IsWithinNewArrivalWindow(now.AddDays(-7), now));
    }
}
