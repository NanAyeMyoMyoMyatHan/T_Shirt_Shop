using Customer_Model.Features.Auth;
using T_Shirt_Shop_Shared;

namespace Customer_Domain.Features.Customer.Auth;

public interface ICustomerAuthService
{
    Task<Result<CustomerLoginResponseModel>> LoginAsync(
        CustomerLoginRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<CustomerRegisterResponseModel>> RegisterAsync(
        CustomerRegisterRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<CustomerLogoutResponseModel>> LogoutAsync(
        int userId,
        string jti,
        DateTime expiresAt,
        CancellationToken cancellationToken = default);

    Task<Result<GetCurrentCustomerResponseModel>> GetCurrentCustomerAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<Result<UpdateCustomerProfileResponseModel>> UpdateProfileAsync(
        int userId,
        UpdateCustomerProfileRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<ChangeCustomerPasswordResponseModel>> ChangePasswordAsync(
        int userId,
        ChangeCustomerPasswordRequestModel request,
        CancellationToken cancellationToken = default);

    Task<Result<UploadCustomerProfilePhotoResponseModel>> UpdateProfilePhotoAsync(
        int userId,
        string profileImageUrl,
        CancellationToken cancellationToken = default);

    Task<bool> IsTokenRevokedAsync(string jti, CancellationToken cancellationToken = default);
}
