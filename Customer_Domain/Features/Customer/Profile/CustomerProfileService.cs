using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Customer_Model.Features.Profile;
using T_Shirt_Shop_Database.AppDbContextModels;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Profile;

public interface ICustomerProfileService
{
    Task<Result<GetCustomerAddressesResponseModel>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<SaveCustomerAddressResponseModel>> SaveAddressAsync(
        int userId,
        SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<DeleteCustomerAddressResponseModel>> DeleteAddressAsync(
        int userId,
        int addressId,
        CancellationToken cancellationToken = default);

    Task<Result<GetCustomerLoyaltyResponseModel>> GetLoyaltyAsync(
        int userId,
        CancellationToken cancellationToken = default);
}

public sealed partial class CustomerProfileService : ICustomerProfileService
{
    [GeneratedRegex(@"^[A-Za-z\s.'-]+$")]
    private static partial Regex AllowedNamePattern();

    [GeneratedRegex(@"^[0-9]+$")]
    private static partial Regex DigitsOnlyPattern();

    private const string LoyaltyEnabledSettingKey = "Loyalty:IsEnabled";

    private readonly AppDbContext _database;
    private readonly ILogger<CustomerProfileService> _logger;

    public CustomerProfileService(AppDbContext database, ILogger<CustomerProfileService> logger)
    {
        _database = database;
        _logger = logger;
    }

    public async Task<Result<GetCustomerAddressesResponseModel>> GetAddressesAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerAddressesResponseModel>.UnauthorizedError("Please sign in to view your addresses.");
            }

            var addresses = await _database.TblUserAddresses
                .AsNoTracking()
                .Where(a => a.UserId == userId && !a.IsDeleted)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync(cancellationToken);

            return Result<GetCustomerAddressesResponseModel>.Success(
                new GetCustomerAddressesResponseModel
                {
                    Addresses = addresses.Select(MapAddress).ToList()
                },
                "Addresses loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetAddressesAsync => Failed loading addresses for UserId={UserId}", userId);
            return Result<GetCustomerAddressesResponseModel>.SystemError("Unable to load saved addresses.");
        }
    }

    public async Task<Result<SaveCustomerAddressResponseModel>> SaveAddressAsync(
        int userId,
        SaveCustomerAddressRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<SaveCustomerAddressResponseModel>.UnauthorizedError("Please sign in to save an address.");
            }

            if (request is null)
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError("Address details are required.");
            }

            var recipientName = request.RecipientName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(recipientName) || !AllowedNamePattern().IsMatch(recipientName))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Recipient name is required and must contain English letters only.");
            }

            var phoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(phoneNumber) || !DigitsOnlyPattern().IsMatch(phoneNumber))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Phone number is required and must contain digits (0-9) only.");
            }

            if (string.IsNullOrWhiteSpace(request.AddressLine)
                || string.IsNullOrWhiteSpace(request.Township)
                || string.IsNullOrWhiteSpace(request.City))
            {
                return Result<SaveCustomerAddressResponseModel>.ValidationError(
                    "Address line, township, and city are required.");
            }

            if (request.IsDefault)
            {
                var existingDefaults = await _database.TblUserAddresses
                    .Where(a => a.UserId == userId && !a.IsDeleted && a.IsDefault)
                    .ToListAsync(cancellationToken);

                foreach (var item in existingDefaults)
                {
                    item.IsDefault = false;
                }
            }

            TblUserAddress? entity = null;
            if (request.AddressId.HasValue && request.AddressId.Value > 0)
            {
                entity = await _database.TblUserAddresses
                    .FirstOrDefaultAsync(
                        a => a.AddressId == request.AddressId.Value && a.UserId == userId && !a.IsDeleted,
                        cancellationToken);
            }

            var now = DateTime.UtcNow;
            if (entity is null)
            {
                entity = new TblUserAddress
                {
                    UserId = userId,
                    CreatedAt = now,
                    IsDeleted = false
                };
                _database.TblUserAddresses.Add(entity);
            }
            else
            {
                entity.UpdatedAt = now;
            }

            entity.AddressLabel = string.IsNullOrWhiteSpace(request.AddressLabel) ? "Home" : request.AddressLabel.Trim();
            entity.RecipientName = recipientName;
            entity.PhoneNumber = phoneNumber;
            entity.AddressLine = request.AddressLine.Trim();
            entity.Township = request.Township.Trim();
            entity.City = request.City.Trim();
            entity.StateOrRegion = string.IsNullOrWhiteSpace(request.StateOrRegion) ? request.City.Trim() : request.StateOrRegion.Trim();
            entity.PostalCode = string.IsNullOrWhiteSpace(request.PostalCode) ? null : request.PostalCode.Trim();
            entity.IsDefault = request.IsDefault;

            await _database.SaveChangesAsync(cancellationToken);

            return Result<SaveCustomerAddressResponseModel>.Success(
                new SaveCustomerAddressResponseModel { Address = MapAddress(entity) },
                "Address saved.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] SaveAddressAsync => Failed saving address for UserId={UserId}", userId);
            return Result<SaveCustomerAddressResponseModel>.SystemError("Could not save the address.");
        }
    }

    public async Task<Result<DeleteCustomerAddressResponseModel>> DeleteAddressAsync(
        int userId,
        int addressId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<DeleteCustomerAddressResponseModel>.UnauthorizedError("Please sign in to delete an address.");
            }

            var address = await _database.TblUserAddresses
                .FirstOrDefaultAsync(
                    a => a.AddressId == addressId && a.UserId == userId && !a.IsDeleted,
                    cancellationToken);

            if (address is null)
            {
                return Result<DeleteCustomerAddressResponseModel>.NotFoundError("Address not found.");
            }

            address.IsDeleted = true;
            address.DeletedAt = DateTime.UtcNow;
            address.DeletedBy = userId;
            await _database.SaveChangesAsync(cancellationToken);

            return Result<DeleteCustomerAddressResponseModel>.Success(
                new DeleteCustomerAddressResponseModel { IsDeleted = true },
                "Address removed.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] DeleteAddressAsync => Failed deleting address {AddressId}", addressId);
            return Result<DeleteCustomerAddressResponseModel>.SystemError("Could not remove the address.");
        }
    }

    public async Task<Result<GetCustomerLoyaltyResponseModel>> GetLoyaltyAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (userId <= 0)
            {
                return Result<GetCustomerLoyaltyResponseModel>.UnauthorizedError("Please sign in to view loyalty points.");
            }

            var setting = await _database.TblSystemSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.SettingKey == LoyaltyEnabledSettingKey, cancellationToken);

            var isEnabled = setting is null
                || (bool.TryParse(setting.SettingValue, out var parsed) && parsed);

            if (!isEnabled)
            {
                return Result<GetCustomerLoyaltyResponseModel>.Success(
                    new GetCustomerLoyaltyResponseModel
                    {
                        IsEnabled = false
                    },
                    "Loyalty point system is currently disabled.");
            }

            var loyalty = await _database.TblCustomerLoyaltyPoints
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.UserId == userId, cancellationToken);

            if (loyalty is null)
            {
                return Result<GetCustomerLoyaltyResponseModel>.Success(
                    new GetCustomerLoyaltyResponseModel
                    {
                        IsEnabled = true,
                        CurrentBalance = 0m,
                        LifetimePoints = 0m,
                        RedeemedPoints = 0m,
                        TierName = "Warm Member"
                    },
                    "Loyalty summary loaded.");
            }

            var redeemed = Math.Max(0m, loyalty.LifetimePoints - loyalty.CurrentBalance);
            var tierName = loyalty.LifetimePoints switch
            {
                >= 5000m => "Velvet Cocoa VIP",
                >= 1500m => "Caramel Club",
                _ => "Warm Member"
            };

            return Result<GetCustomerLoyaltyResponseModel>.Success(
                new GetCustomerLoyaltyResponseModel
                {
                    IsEnabled = true,
                    CurrentBalance = loyalty.CurrentBalance,
                    LifetimePoints = loyalty.LifetimePoints,
                    RedeemedPoints = redeemed,
                    TierName = tierName,
                    LastSyncedAt = loyalty.LastSyncedAt
                },
                "Loyalty summary loaded.");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "[Customer_Domain] GetLoyaltyAsync => Failed loading loyalty for UserId={UserId}", userId);
            return Result<GetCustomerLoyaltyResponseModel>.SystemError("Unable to load loyalty points right now.");
        }
    }

    private static CustomerAddressModel MapAddress(TblUserAddress entity) => new()
    {
        AddressId = entity.AddressId,
        AddressLabel = entity.AddressLabel,
        RecipientName = entity.RecipientName,
        PhoneNumber = entity.PhoneNumber,
        AddressLine = entity.AddressLine,
        Township = entity.Township,
        City = entity.City,
        StateOrRegion = entity.StateOrRegion,
        PostalCode = entity.PostalCode,
        IsDefault = entity.IsDefault
    };
}
