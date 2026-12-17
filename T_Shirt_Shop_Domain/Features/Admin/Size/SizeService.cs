using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Sizes;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Size;

public interface ISizeService
{
    Task<Result<GetSizesResponseModel>> GetSizesAsync(CancellationToken cancellationToken = default);
}

public sealed class SizeService : ISizeService
{
    private readonly AppDbContext _database;
    private readonly ILogger<SizeService> _logger;

    public SizeService(AppDbContext database, ILogger<SizeService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<GetSizesResponseModel>> GetSizesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var sizes = await _database.TblSizes
                .AsNoTracking()
                .Where(size => !size.IsDeleted)
                .OrderBy(size => size.SizeId)
                .Select(size => new SizeResponseModel
                {
                    SizeId = size.SizeId,
                    SizeName = size.SizeName,
                    CreatedAt = size.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return Result<GetSizesResponseModel>.Success(new GetSizesResponseModel
            {
                Sizes = sizes
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetSizesAsync => Failed to load sizes.");
            return Result<GetSizesResponseModel>.SystemError("Could not load sizes. Please try again.");
        }
    }
}
