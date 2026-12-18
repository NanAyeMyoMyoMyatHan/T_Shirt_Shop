using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Model.Features.Permissions;
using Admin_Model.Features.Users;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Permissions;

public interface IPermissionManagementService
{
    Task<Result<GetRolePermissionsResponseModel>> GetRolePermissionsAsync(
        GetRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<UpdateRolePermissionsResponseModel>> UpdateRolePermissionsAsync(
        UpdateRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default);
}

public sealed class PermissionManagementService : IPermissionManagementService
{
    private static readonly string[] ProtectedAdminPermissionCodes =
    {
        "DASHBOARD_VIEW",
        "PERMISSION_VIEW",
        "PERMISSION_EDIT"
    };

    private readonly AppDbContext _database;
    private readonly PermissionValidationPolicy _validationPolicy;
    private readonly ILogger<PermissionManagementService> _logger;

    public PermissionManagementService(
        AppDbContext database,
        PermissionValidationPolicy validationPolicy,
        ILogger<PermissionManagementService> logger)
    {
        _database = database;
        _validationPolicy = validationPolicy;
        _logger = logger;
    }

    public async Task<Result<GetRolePermissionsResponseModel>> GetRolePermissionsAsync(
        GetRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "[Admin_Domain] GetRolePermissionsAsync => Loading role permission matrix. RoleId={RoleId}",
                request?.RoleId ?? 0);

            var roles = await _database.TblRoles
                .AsNoTracking()
                .Where(role => !role.IsDeleted
                               && role.IsActive
                               && (role.RoleName == PermissionValidationPolicy.AdminRoleName
                                   || role.RoleName == PermissionValidationPolicy.StaffRoleName))
                .OrderByDescending(role => role.IsAdminAccess)
                .ThenBy(role => role.RoleId)
                .Select(role => new RoleOptionModel
                {
                    RoleId = role.RoleId,
                    RoleName = role.RoleName,
                    Description = role.Description,
                    IsAdminAccess = role.IsAdminAccess
                })
                .ToListAsync(cancellationToken);

            if (roles.Count == 0)
            {
                return Result<GetRolePermissionsResponseModel>.NotFoundError(
                    "No active Staff or Admin roles were found.");
            }

            RoleOptionModel? selectedRole;
            if (request is not null && request.RoleId > 0)
            {
                selectedRole = roles.FirstOrDefault(role => role.RoleId == request.RoleId);
                if (selectedRole is null)
                {
                    return Result<GetRolePermissionsResponseModel>.ValidationError(
                        "Permissions can only be managed for the Staff and Admin roles.");
                }
            }
            else
            {
                selectedRole = roles.FirstOrDefault(role => role.IsAdminAccess) ?? roles[0];
            }

            var permissions = await _database.Database
                .SqlQuery<RolePermissionItemModel>(
                    $"EXEC dbo.sp_GetPermissionsByRoleId @RoleId = {selectedRole.RoleId}")
                .ToListAsync(cancellationToken);

            var response = new GetRolePermissionsResponseModel
            {
                Roles = roles,
                SelectedRoleId = selectedRole.RoleId,
                SelectedRoleName = selectedRole.RoleName,
                SelectedRoleDescription = selectedRole.Description,
                IsAdminAccess = selectedRole.IsAdminAccess,
                Permissions = permissions
            };

            return Result<GetRolePermissionsResponseModel>.Success(response);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] GetRolePermissionsAsync => Failed to load role permissions. RoleId={RoleId}",
                request?.RoleId ?? 0);
            return Result<GetRolePermissionsResponseModel>.SystemError("Could not load role permissions. Please try again.");
        }
    }

    public async Task<Result<UpdateRolePermissionsResponseModel>> UpdateRolePermissionsAsync(
        UpdateRolePermissionsRequestModel request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var validation = _validationPolicy.ValidateUpdate(request);
            if (!validation.IsSuccess)
            {
                return Result<UpdateRolePermissionsResponseModel>.ValidationError(validation.Message);
            }

            var role = await _database.TblRoles
                .FirstOrDefaultAsync(
                    item => item.RoleId == request.RoleId && !item.IsDeleted && item.IsActive,
                    cancellationToken);

            if (role is null)
            {
                return Result<UpdateRolePermissionsResponseModel>.NotFoundError("Selected role was not found or is inactive.");
            }

            var roleValidation = _validationPolicy.ValidateManageableRole(role.RoleName);
            if (!roleValidation.IsSuccess)
            {
                return Result<UpdateRolePermissionsResponseModel>.ValidationError(roleValidation.Message);
            }

            var requestedIds = request.PermissionIds.Distinct().ToArray();
            var activePermissions = await _database.TblPermissions
                .AsNoTracking()
                .Where(permission => permission.IsActive)
                .ToListAsync(cancellationToken);

            var activeMap = activePermissions.ToDictionary(permission => permission.PermissionId);
            if (requestedIds.Any(id => !activeMap.ContainsKey(id)))
            {
                return Result<UpdateRolePermissionsResponseModel>.ValidationError(
                    "One or more selected permissions are invalid or inactive.");
            }

            var selectedPermissions = requestedIds
                .Select(id => activeMap[id])
                .OrderBy(permission => permission.PermissionCode)
                .ToList();

            if (string.Equals(role.RoleName, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                var selectedCodes = selectedPermissions
                    .Select(permission => permission.PermissionCode)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                if (ProtectedAdminPermissionCodes.Any(code => !selectedCodes.Contains(code)))
                {
                    return Result<UpdateRolePermissionsResponseModel>.ValidationError(
                        "The Admin role must keep Dashboard and Permission Management permissions.");
                }
            }

            var existingLinks = await _database.TblRolePermissions
                .Where(link => link.RoleId == role.RoleId)
                .ToListAsync(cancellationToken);

            var requestedIdSet = requestedIds.ToHashSet();
            var existingIdSet = existingLinks.Select(link => link.PermissionId).ToHashSet();

            var toRemove = existingLinks
                .Where(link => !requestedIdSet.Contains(link.PermissionId))
                .ToList();

            if (toRemove.Count > 0)
            {
                _database.TblRolePermissions.RemoveRange(toRemove);
            }

            var nowUtc = DateTime.UtcNow;
            var toAdd = requestedIds
                .Where(id => !existingIdSet.Contains(id))
                .Select(id => new TblRolePermission
                {
                    RoleId = role.RoleId,
                    PermissionId = id,
                    CreatedAt = nowUtc
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                _database.TblRolePermissions.AddRange(toAdd);
            }

            role.UpdatedAt = nowUtc;
            await _database.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "[Admin_Domain] UpdateRolePermissionsAsync => Role permissions updated successfully. RoleId={RoleId}, AssignedCount={AssignedCount}",
                role.RoleId,
                selectedPermissions.Count);

            var response = new UpdateRolePermissionsResponseModel
            {
                RoleId = role.RoleId,
                RoleName = role.RoleName,
                AssignedCount = selectedPermissions.Count,
                AssignedPermissionCodes = selectedPermissions.Select(item => item.PermissionCode).ToList()
            };

            return Result<UpdateRolePermissionsResponseModel>.Success(
                response,
                $"Permissions for '{role.RoleName}' updated successfully.");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "[Admin_Domain] UpdateRolePermissionsAsync => Failed to update role permissions. RoleId={RoleId}",
                request?.RoleId ?? 0);
            return Result<UpdateRolePermissionsResponseModel>.SystemError(
                "Could not update role permissions. Please try again.");
        }
    }
}
