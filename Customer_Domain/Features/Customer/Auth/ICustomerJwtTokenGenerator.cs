using Customer_Model.Features.Auth;

namespace Customer_Domain.Features.Customer.Auth;

public interface ICustomerJwtTokenGenerator
{
    GeneratedCustomerJwtToken GenerateToken(CustomerUserInfoModel customer);
}
