using T_Shirt_Shop_Shared;

namespace Admin_Model.Features.Feedback;

public sealed class GetFeedbackPagedListRequestModel
{
    public string? SearchTerm { get; set; }
    public string StatusFilter { get; set; } = "All";
    public int PageNo { get; set; } = DevCode.DefaultPageNo;
    public int PageSize { get; set; } = DevCode.DefaultPageSize;
}

public sealed class FeedbackItemModel
{
    public int FeedbackId { get; set; }
    public int? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "New";
    public string? AdminNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class GetFeedbackPagedListResponseModel
{
    public IReadOnlyList<FeedbackItemModel> Items { get; set; } = Array.Empty<FeedbackItemModel>();
    public int TotalCount { get; set; }
    public int PageNo { get; set; }
    public int PageSize { get; set; }
}

public sealed class UpdateFeedbackStatusRequestModel
{
    public int FeedbackId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? AdminNote { get; set; }
}

public sealed class UpdateFeedbackStatusResponseModel
{
    public int FeedbackId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
