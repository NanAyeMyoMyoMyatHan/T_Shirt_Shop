using Admin_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Admin_Domain.Features.Admin.Auth;

public interface IAuthService
{
    Task<Result<LoginResponseModel>> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default);

    Task<Result<LogoutResponseModel>> LogoutAsync(
        int userId,
        string jti,
        DateTime expiresAt,
        CancellationToken cancellationToken = default);

    Task<Result<GetCurrentAdminResponseModel>> GetCurrentAdminAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<UpdateCurrentAdminProfileResponseModel>> UpdateCurrentAdminProfileAsync(
        int userId,
        UpdateCurrentAdminProfileRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<ChangeCurrentAdminPasswordResponseModel>> ChangeCurrentAdminPasswordAsync(
        int userId,
        ChangeCurrentAdminPasswordRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<UploadAdminProfilePhotoResponseModel>> UpdateAdminProfilePhotoAsync(
        int userId,
        string profileImageUrl,
        CancellationToken cancellationToken = default);

    Task<Result<GetCurrentPermissionsResponseModel>> GetCurrentPermissionsAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<bool> HasPermissionAsync(
        int userId,
        string permissionCode,
        CancellationToken cancellationToken = default);

    Task<bool> IsTokenRevokedAsync(
        string jti,
        CancellationToken cancellationToken = default);
}
