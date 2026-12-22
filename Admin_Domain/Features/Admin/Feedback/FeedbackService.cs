using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Admin_Model.Features.Feedback;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Feedback;

public interface IFeedbackService
{
    Task<Result<GetFeedbackPagedListResponseModel>> GetPagedListAsync(
        GetFeedbackPagedListRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<UpdateFeedbackStatusResponseModel>> UpdateStatusAsync(
        UpdateFeedbackStatusRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed class FeedbackService : IFeedbackService
{
    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "New",
        "Reviewed",
        "Resolved"
    };

    private readonly AppDbContext _database;
    private readonly ILogger<FeedbackService> _logger;

    public FeedbackService(AppDbContext database, ILogger<FeedbackService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<GetFeedbackPagedListResponseModel>> GetPagedListAsync(
        GetFeedbackPagedListRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            request ??= new GetFeedbackPagedListRequestModel();
            var pageNo = Math.Max(DevCode.DefaultPageNo, request.PageNo);
            var pageSize = request.PageSize.NormalizePageSize();

            var query = _database.TblContactFeedbacks.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(request.StatusFilter)
                && !string.Equals(request.StatusFilter, "All", StringComparison.OrdinalIgnoreCase))
            {
                var status = request.StatusFilter.Trim();
                query = query.Where(f => f.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(request.SearchTerm))
            {
                var term = request.SearchTerm.Trim();
                query = query.Where(f =>
                    f.FullName.Contains(term)
                    || f.Email.Contains(term)
                    || f.Subject.Contains(term)
                    || f.Message.Contains(term));
            }

            var totalCount = await query.CountAsync(cancellationToken);
            var items = await query
                .OrderByDescending(f => f.CreatedAt)
                .Skip((pageNo - 1) * pageSize)
                .Take(pageSize)
                .Select(f => new FeedbackItemModel
                {
                    FeedbackId = f.FeedbackId,
                    UserId = f.UserId,
                    FullName = f.FullName,
                    Email = f.Email,
                    Subject = f.Subject,
                    Message = f.Message,
                    Status = f.Status,
                    AdminNote = f.AdminNote,
                    CreatedAt = f.CreatedAt,
                    UpdatedAt = f.UpdatedAt
                })
                .ToListAsync(cancellationToken);

            return Result<GetFeedbackPagedListResponseModel>.Success(new GetFeedbackPagedListResponseModel
            {
                Items = items,
                TotalCount = totalCount,
                PageNo = pageNo,
                PageSize = pageSize
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] GetPagedListAsync => Failed loading customer feedback.");
            return Result<GetFeedbackPagedListResponseModel>.SystemError("Could not load customer feedback.");
        }
    }

    public async Task<Result<UpdateFeedbackStatusResponseModel>> UpdateStatusAsync(
        UpdateFeedbackStatusRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null || request.FeedbackId <= 0)
            {
                return Result<UpdateFeedbackStatusResponseModel>.ValidationError("Feedback ID is required.");
            }

            var status = request.Status?.Trim() ?? string.Empty;
            if (!AllowedStatuses.Contains(status))
            {
                return Result<UpdateFeedbackStatusResponseModel>.ValidationError("Status must be New, Reviewed, or Resolved.");
            }

            var entity = await _database.TblContactFeedbacks
                .FirstOrDefaultAsync(f => f.FeedbackId == request.FeedbackId, cancellationToken);

            if (entity is null)
            {
                return Result<UpdateFeedbackStatusResponseModel>.NotFoundError("Feedback entry was not found.");
            }

            var normalizedStatus = AllowedStatuses.First(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
            var nowUtc = DateTime.UtcNow;

            entity.Status = normalizedStatus;
            entity.AdminNote = string.IsNullOrWhiteSpace(request.AdminNote) ? null : request.AdminNote.Trim();
            entity.UpdatedAt = nowUtc;

            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateStatusAsync => Feedback status updated. FeedbackId={FeedbackId}, Status={Status}",
                entity.FeedbackId,
                entity.Status);

            return Result<UpdateFeedbackStatusResponseModel>.Success(
                new UpdateFeedbackStatusResponseModel
                {
                    FeedbackId = entity.FeedbackId,
                    Status = entity.Status,
                    UpdatedAt = nowUtc
                },
                "Feedback status updated.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Admin_Domain] UpdateStatusAsync => Failed updating feedback status. FeedbackId={FeedbackId}", request?.FeedbackId ?? 0);
            return Result<UpdateFeedbackStatusResponseModel>.SystemError("Could not update feedback status.");
        }
    }
}
