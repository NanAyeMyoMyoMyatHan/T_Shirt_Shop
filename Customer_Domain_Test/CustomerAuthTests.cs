using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Customer_Api.Services;
using Customer_Domain.Features.Customer.Auth;
using Customer_Model.Features.Auth;
using Customer_Ui.Services;
using T_Shirt_Shop_Database.AppDbContextModels;
using Xunit;

namespace Customer_Domain_Test;

public sealed class CustomerAuthTests
{
    [Fact]
    public void ValidateLogin_RejectsInvalidOrMyanmarInputsAndAcceptsValidIdentifier()
    {
        var policy = new CustomerAuthValidationPolicy();

        Assert.False(policy.ValidateLogin(null).IsSuccess);
        Assert.False(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "", Password = "Password1!" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "customer user", Password = "Password1!" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "မြန်မာ", Password = "Password1!" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "susu", Password = "" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "susu", Password = "စကားဝှက်" }).IsSuccess);

        Assert.True(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "susu.aung_1", Password = "Password1!" }).IsSuccess);
        Assert.True(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "susu@example.com", Password = "Password1!" }).IsSuccess);
        Assert.True(policy.ValidateLogin(new CustomerLoginRequestModel { UsernameOrEmail = "09123456789", Password = "Password1!" }).IsSuccess);
    }

    [Fact]
    public void ValidateRegister_ValidatesAllFieldsAndRejectsMyanmarOrMismatchedPasswords()
    {
        var policy = new CustomerAuthValidationPolicy();

        Assert.False(policy.ValidateRegister(null).IsSuccess);

        var myanmarName = ValidRegisterRequest();
        myanmarName.FullName = "စုစုအောင်";
        Assert.False(policy.ValidateRegister(myanmarName).IsSuccess);

        var spaceUsername = ValidRegisterRequest();
        spaceUsername.Username = "su su";
        Assert.False(policy.ValidateRegister(spaceUsername).IsSuccess);

        var invalidEmail = ValidRegisterRequest();
        invalidEmail.Email = "invalid-email";
        Assert.False(policy.ValidateRegister(invalidEmail).IsSuccess);

        var nonDigitPhone = ValidRegisterRequest();
        nonDigitPhone.Phone = "09-123-456";
        Assert.False(policy.ValidateRegister(nonDigitPhone).IsSuccess);

        var myanmarPhone = ValidRegisterRequest();
        myanmarPhone.Phone = "၀၉၁၂၃၄၅၆၇";
        Assert.False(policy.ValidateRegister(myanmarPhone).IsSuccess);

        var mismatchedPassword = ValidRegisterRequest();
        mismatchedPassword.ConfirmPassword = "DifferentPassword1!";
        Assert.False(policy.ValidateRegister(mismatchedPassword).IsSuccess);

        Assert.True(policy.ValidateRegister(ValidRegisterRequest()).IsSuccess);

        var optionalPhone = ValidRegisterRequest();
        optionalPhone.Phone = null;
        Assert.True(policy.ValidateRegister(optionalPhone).IsSuccess);

        var emailOnlyUsername = ValidRegisterRequest();
        emailOnlyUsername.Username = string.Empty;
        Assert.True(policy.ValidateRegister(emailOnlyUsername).IsSuccess);
    }

    [Fact]
    public void CustomerPasswordHasher_HashesAndVerifiesPassword()
    {
        var user = new TblUser
        {
            UserId = 1,
            FullName = "Su Su Aung",
            Username = "susuaung",
            Email = "susu@example.com",
            Role = "Customer"
        };

        user.PasswordHash = CustomerPasswordHasher.HashPassword(user, "OrganicTee2026!");

        Assert.Equal(
            PasswordVerificationResult.Success,
            CustomerPasswordHasher.VerifyPassword(user, "OrganicTee2026!"));
        Assert.Equal(
            PasswordVerificationResult.Failed,
            CustomerPasswordHasher.VerifyPassword(user, "WrongPassword!"));
    }

    [Fact]
    public void CustomerJwtTokenGenerator_GeneratesTokenWithCustomerClaims()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "Customer_Api",
            Audience = "Customer_Ui",
            SigningKey = "TestSigningKeyWithAtLeast32BytesLength!",
            ExpirationMinutes = 60
        });

        var generator = new CustomerJwtTokenGenerator(options);
        var tokenResult = generator.GenerateToken(new CustomerUserInfoModel
        {
            UserId = 42,
            FullName = "Su Su Aung",
            Username = "susuaung",
            Email = "susu@example.com",
            Role = "Customer",
            IsActive = true
        });

        Assert.False(string.IsNullOrWhiteSpace(tokenResult.AccessToken));
        Assert.Equal("Bearer", tokenResult.TokenType);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(tokenResult.AccessToken);
        Assert.Equal("Customer_Api", jwt.Issuer);
        Assert.Contains(jwt.Claims, c => c.Type == "user_id" && c.Value == "42");
        Assert.Contains(jwt.Claims, c => c.Type == "role" && c.Value == "Customer");
    }

    [Fact]
    public void CustomerAuthSessionStore_CreatesCompletesAndRemovesSessions()
    {
        var store = new CustomerAuthSessionStore();
        var customer = new CustomerUserInfoModel
        {
            UserId = 10,
            FullName = "Su Su Aung",
            Username = "susuaung",
            Email = "susu@example.com",
            Role = "Customer",
            IsActive = true
        };

        var handoffKey = store.CreatePendingHandoff("jwt-token", DateTime.UtcNow.AddMinutes(30), customer);
        var session = store.CompleteHandoff(handoffKey);

        Assert.NotNull(session);
        Assert.Equal("susuaung", session.Customer.Username);
        Assert.Null(store.CompleteHandoff(handoffKey));
        Assert.NotNull(store.GetSession(session.SessionId));

        store.RemoveSession(session.SessionId);
        Assert.Null(store.GetSession(session.SessionId));
    }

    private static CustomerRegisterRequestModel ValidRegisterRequest() => new()
    {
        FullName = "Su Su Aung",
        Username = "susuaung",
        Email = "susu@example.com",
        Phone = "09123456789",
        Password = "Password123!",
        ConfirmPassword = "Password123!"
    };
}
