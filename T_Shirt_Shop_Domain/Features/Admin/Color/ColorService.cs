using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Model.Features.Colors;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Domain.Features.Admin.Color;

public interface IColorService
{
    Task<Result<GetColorsResponseModel>> GetColorsAsync(CancellationToken cancellationToken = default);
    Task<Result<CreateColorResponseModel>> CreateColorAsync(CreateColorRequestModel request, CancellationToken cancellationToken = default);
    Task<Result<BulkCreateColorsResponseModel>> BulkCreateColorsAsync(BulkCreateColorsRequestModel request, CancellationToken cancellationToken = default);
}

public sealed class ColorService : IColorService
{
    private readonly AppDbContext _database;
    private readonly ColorValidationPolicy _validationPolicy;
    private readonly ILogger<ColorService> _logger;

    public ColorService(
        AppDbContext database,
        ColorValidationPolicy validationPolicy,
        ILogger<ColorService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetColorsResponseModel>> GetColorsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var colors = await _database.TblColors
                .AsNoTracking()
                .Where(color => !color.IsDeleted)
                .OrderBy(color => color.ColorName)
                .Select(color => new ColorResponseModel
                {
                    ColorId = color.ColorId,
                    ColorName = color.ColorName,
                    ColorCode = color.ColorCode,
                    CreatedAt = color.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return Result<GetColorsResponseModel>.Success(new GetColorsResponseModel
            {
                Colors = colors
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] GetColorsAsync => Failed to load colors.");
            return Result<GetColorsResponseModel>.SystemError("Could not load colors. Please try again.");
        }
    }

    public async Task<Result<CreateColorResponseModel>> CreateColorAsync(
        CreateColorRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateCreate(request);
            if (!validation.IsSuccess)
            {
                return Result<CreateColorResponseModel>.ValidationError(validation.Message);
            }

            var normalizedName = request.ColorName.Trim();
            var normalizedHex = ColorValidationPolicy.NormalizeColorCode(request.ColorCode);

            var duplicateName = await _database.TblColors
                .AsNoTracking()
                .AnyAsync(
                    color => !color.IsDeleted && color.ColorName.ToLower() == normalizedName.ToLower(),
                    cancellationToken);

            if (duplicateName)
            {
                return Result<CreateColorResponseModel>.ConflictValidationError(
                    $"A color named '{normalizedName}' already exists.");
            }

            var entity = new TblColor
            {
                ColorName = normalizedName,
                ColorCode = normalizedHex,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };

            _database.TblColors.Add(entity);
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] CreateColorAsync => Color created successfully. ColorId={ColorId}, ColorName={ColorName}",
                entity.ColorId,
                entity.ColorName);

            return Result<CreateColorResponseModel>.Success(
                new CreateColorResponseModel
                {
                    ColorId = entity.ColorId,
                    ColorName = entity.ColorName,
                    ColorCode = entity.ColorCode,
                    CreatedAt = entity.CreatedAt
                },
                $"Color '{entity.ColorName}' added.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] CreateColorAsync => Failed to create color.");
            return Result<CreateColorResponseModel>.SystemError("Could not create color. Please try again.");
        }
    }

    public async Task<Result<BulkCreateColorsResponseModel>> BulkCreateColorsAsync(
        BulkCreateColorsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request is null || request.Colors.Count == 0)
            {
                return Result<BulkCreateColorsResponseModel>.ValidationError("Add at least one color to save.");
            }

            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var normalizedItems = new List<(string Name, string Hex)>();

            foreach (var item in request.Colors)
            {
                var validation = _validationPolicy.ValidateCreate(item);
                if (!validation.IsSuccess)
                {
                    return Result<BulkCreateColorsResponseModel>.ValidationError(validation.Message);
                }

                var name = item.ColorName.Trim();
                var hex = ColorValidationPolicy.NormalizeColorCode(item.ColorCode);

                if (!seenNames.Add(name))
                {
                    return Result<BulkCreateColorsResponseModel>.ValidationError(
                        $"Duplicate color name '{name}' in the list.");
                }

                normalizedItems.Add((name, hex));
            }

            var existingNames = await _database.TblColors
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .Select(c => c.ColorName.ToLower())
                .ToListAsync(cancellationToken);

            var existingSet = existingNames.ToHashSet();
            var conflict = normalizedItems.FirstOrDefault(i => existingSet.Contains(i.Name.ToLower()));
            if (!string.IsNullOrWhiteSpace(conflict.Name))
            {
                return Result<BulkCreateColorsResponseModel>.ConflictValidationError(
                    $"A color named '{conflict.Name}' already exists.");
            }

            var nowUtc = DateTime.UtcNow;
            var entities = normalizedItems.Select(item => new TblColor
            {
                ColorName = item.Name,
                ColorCode = item.Hex,
                IsDeleted = false,
                CreatedAt = nowUtc
            }).ToList();

            _database.TblColors.AddRange(entities);
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[T_Shirt_Shop_Domain] BulkCreateColorsAsync => Created {Count} color(s).",
                entities.Count);

            var response = new BulkCreateColorsResponseModel
            {
                CreatedCount = entities.Count,
                Colors = entities.Select(entity => new ColorResponseModel
                {
                    ColorId = entity.ColorId,
                    ColorName = entity.ColorName,
                    ColorCode = entity.ColorCode,
                    CreatedAt = entity.CreatedAt
                }).ToList()
            };

            return Result<BulkCreateColorsResponseModel>.Success(
                response,
                $"{entities.Count} color(s) added.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[T_Shirt_Shop_Domain] BulkCreateColorsAsync => Failed to create colors.");
            return Result<BulkCreateColorsResponseModel>.SystemError("Could not create colors. Please try again.");
        }
    }
}
