namespace T_Shirt_Shop_Shared;

public static class DevCode
{
    public const int DefaultPageNo = 1;
    public const int DefaultPageSize = 10;

    public static IReadOnlyList<int> PageSizeOptions { get; } = Array.AsReadOnly(new[] { 10, 20, 50, 100 });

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

    public static int NormalizePageNo(this int pageNo)
    {
        return Math.Max(pageNo, DefaultPageNo);
    }

    public static int GetPageOffset(this int pageNo, int pageSize)
    {
        var normalizedPageNo = pageNo.NormalizePageNo();
        var normalizedPageSize = pageSize.IsValidPageSize() ? pageSize : DefaultPageSize;
        var offset = ((long)normalizedPageNo - DefaultPageNo) * normalizedPageSize;

        return (int)Math.Min(offset, int.MaxValue);
    }
}
