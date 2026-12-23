namespace T_Shirt_Shop_Shared;

public static class DevCode
{
    public const int DefaultPageNo = 1;
    public const int DefaultPageSize = 10;
    public const int DefaultShopPageSize = 8;

    public static IReadOnlyList<int> PageSizeOptions { get; } = Array.AsReadOnly(new[] { 8, 10, 20, 50, 100 });

    public static bool IsValidPageSize(this int pageSize)
    {
        return PageSizeOptions.Contains(pageSize);
    }

    public static Result<int> ValidatePageSize(this int pageSize)
    {
        return pageSize.IsValidPageSize()
            ? Result<int>.Success(pageSize)
            : Result<int>.ValidationError("Select a page size from the available options.");
    }

    public static int NormalizePageSize(this int pageSize)
    {
        return pageSize.IsValidPageSize() ? pageSize : DefaultPageSize;
    }

    public static int NormalizePageNo(this int pageNo)
    {
        return Math.Max(pageNo, DefaultPageNo);
    }

    public static int GetPageOffset(this int pageNo, int pageSize)
    {
        var normalizedPageNo = pageNo.NormalizePageNo();
        var normalizedPageSize = pageSize.NormalizePageSize();
        var offset = ((long)normalizedPageNo - DefaultPageNo) * normalizedPageSize;

        return (int)Math.Min(offset, int.MaxValue);
    }

    public static int GetTotalPages(this int totalCount, int pageSize)
    {
        if (totalCount <= 0)
        {
            return DefaultPageNo;
        }

        var normalizedPageSize = pageSize.NormalizePageSize();
        return (int)Math.Ceiling(totalCount / (double)normalizedPageSize);
    }

    public static int ClampPageNo(this int pageNo, int totalCount, int pageSize)
    {
        var totalPages = totalCount.GetTotalPages(pageSize);
        return Math.Clamp(pageNo.NormalizePageNo(), DefaultPageNo, totalPages);
    }

    public static bool HasPreviousPage(this int pageNo)
    {
        return pageNo.NormalizePageNo() > DefaultPageNo;
    }

    public static bool HasNextPage(this int pageNo, int totalCount, int pageSize)
    {
        return pageNo.NormalizePageNo() < totalCount.GetTotalPages(pageSize);
    }

    public static int GetStartItemNumber(this int pageNo, int pageSize, int totalCount)
    {
        if (totalCount <= 0)
        {
            return 0;
        }

        var clampedPage = pageNo.ClampPageNo(totalCount, pageSize);
        var normalizedPageSize = pageSize.NormalizePageSize();
        return ((clampedPage - 1) * normalizedPageSize) + 1;
    }

    public static int GetEndItemNumber(this int pageNo, int pageSize, int totalCount)
    {
        if (totalCount <= 0)
        {
            return 0;
        }

        var clampedPage = pageNo.ClampPageNo(totalCount, pageSize);
        var normalizedPageSize = pageSize.NormalizePageSize();
        return Math.Min(clampedPage * normalizedPageSize, totalCount);
    }

    public static IReadOnlyList<int> GetVisiblePageNumbers(
        this int pageNo,
        int totalCount,
        int pageSize,
        int maxVisiblePages = 5)
    {
        var totalPages = totalCount.GetTotalPages(pageSize);
        var current = pageNo.ClampPageNo(totalCount, pageSize);
        var window = Math.Max(maxVisiblePages, 3);

        var half = window / 2;
        var start = Math.Max(DefaultPageNo, current - half);
        var end = Math.Min(totalPages, start + window - 1);

        if (end - start + 1 < window)
        {
            start = Math.Max(DefaultPageNo, end - window + 1);
        }

        var pages = new List<int>(end - start + 1);
        for (var page = start; page <= end; page++)
        {
            pages.Add(page);
        }

        return pages;
    }
}
