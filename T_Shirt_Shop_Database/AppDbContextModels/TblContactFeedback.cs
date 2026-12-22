using System;

namespace T_Shirt_Shop_Database.AppDbContextModels;

public partial class TblContactFeedback
{
    public int FeedbackId { get; set; }

    public int? UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string Subject { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string Status { get; set; } = null!;

    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual TblUser? User { get; set; }
}
