using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Admin_Api.Authorization;
using Admin_Api.Services;
using T_Shirt_Shop_Database.AppDbContextModels;
using Admin_Domain.Features.Admin.Auth;
using Admin_Domain.Features.Admin.Permissions;
using Admin_Domain.Features.Admin.User;
using Admin_Model.Features.Auth;
using Admin_Model.Features.Permissions;
using Admin_Model.Features.Users;
using T_Shirt_Shop_Shared;
using T_Shirt_Shop_Shared.Notifications;
using Admin_Ui.Authorization;
using Admin_Ui.Services;
using Xunit;

namespace Admin_Domain_Test;

public sealed class AdminAuthTests
{
    [Fact]
    public void ValidateLogin_RejectsNullEmptyOrMyanmarUsername()
    {
        var policy = new AuthValidationPolicy();

        Assert.False(policy.ValidateLogin(null).IsSuccess);
        Assert.False(policy.ValidateLogin(new LoginRequestModel { Username = "", Password = "secret" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new LoginRequestModel { Username = "admin user", Password = "secret" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new LoginRequestModel { Username = "မြန်မာ", Password = "secret" }).IsSuccess);
        Assert.False(policy.ValidateLogin(new LoginRequestModel { Username = "admin", Password = "" }).IsSuccess);
        Assert.True(policy.ValidateLogin(new LoginRequestModel { Username = "admin.user_1", Password = "secret" }).IsSuccess);
    }

    [Fact]
    public void ValidateProfileUpdate_ValidatesFullNameUsernameEmailAndPhone()
    {
        var policy = new AuthValidationPolicy();

        Assert.False(policy.ValidateUpdateProfile(null).IsSuccess);
        Assert.False(policy.ValidateUpdateProfile(new UpdateCurrentAdminProfileRequestModel
        {
            FullName = "မောင်မောင်",
            Username = "admin.user",
            Email = "admin@everyday.local"
        }).IsSuccess);
        Assert.False(policy.ValidateUpdateProfile(new UpdateCurrentAdminProfileRequestModel
        {
            FullName = "Admin User",
            Username = "admin user",
            Email = "admin@everyday.local"
        }).IsSuccess);
        Assert.False(policy.ValidateUpdateProfile(new UpdateCurrentAdminProfileRequestModel
        {
            FullName = "Admin User",
            Username = "admin.user",
            Email = "invalid-email"
        }).IsSuccess);
        Assert.False(policy.ValidateUpdateProfile(new UpdateCurrentAdminProfileRequestModel
        {
            FullName = "Admin User",
            Username = "admin.user",
            Email = "admin@everyday.local",
            Phone = "09-123"
        }).IsSuccess);

        Assert.True(policy.ValidateUpdateProfile(new UpdateCurrentAdminProfileRequestModel
        {
            FullName = "Admin User",
            Username = "admin.user_01",
            Email = "admin@everyday.local",
            Phone = "09123456789"
        }).IsSuccess);
    }

    [Fact]
    public void ValidatePasswordChange_RequiresCurrentNewAndMatchingConfirmation()
    {
        var policy = new AuthValidationPolicy();

        Assert.False(policy.ValidateChangePassword(null).IsSuccess);
        Assert.False(policy.ValidateChangePassword(new ChangeCurrentAdminPasswordRequestModel
        {
            CurrentPassword = "",
            NewPassword = "NewPass#2026",
            ConfirmNewPassword = "NewPass#2026"
        }).IsSuccess);
        Assert.False(policy.ValidateChangePassword(new ChangeCurrentAdminPasswordRequestModel
        {
            CurrentPassword = "OldPass#2026",
            NewPassword = "",
            ConfirmNewPassword = ""
        }).IsSuccess);
        Assert.False(policy.ValidateChangePassword(new ChangeCurrentAdminPasswordRequestModel
        {
            CurrentPassword = "OldPass#2026",
            NewPassword = "NewPass#2026",
            ConfirmNewPassword = "DifferentPass#2026"
        }).IsSuccess);

        Assert.True(policy.ValidateChangePassword(new ChangeCurrentAdminPasswordRequestModel
        {
            CurrentPassword = "OldPass#2026",
            NewPassword = "NewPass#2026",
            ConfirmNewPassword = "NewPass#2026"
        }).IsSuccess);
    }

    [Fact]
    public void UserPasswordHasher_HashesAndVerifiesPassword()
    {
        var user = new TblUser
        {
            UserId = 1,
            FullName = "Admin",
            Email = "admin@everyday.local",
            Username = "admin",
            Role = "Admin"
        };

        user.PasswordHash = UserPasswordHasher.HashPassword(user, "StrongPass#2026");

        Assert.NotEqual("StrongPass#2026", user.PasswordHash);
        Assert.Equal(PasswordVerificationResult.Success, UserPasswordHasher.VerifyPassword(user, "StrongPass#2026"));
        Assert.Equal(PasswordVerificationResult.Failed, UserPasswordHasher.VerifyPassword(user, "WrongPassword"));
    }

    [Fact]
    public void JwtTokenGenerator_CreatesSignedTokenWithoutSensitiveClaims()
    {
        var options = Options.Create(new JwtOptions
        {
            Issuer = "Admin_Api",
            Audience = "Admin_Ui",
            SigningKey = "UnitTestSigningKey_Minimum32BytesLength!",
            ExpirationMinutes = 30
        });

        var generator = new JwtTokenGenerator(options);
        var user = new AdminUserInfoModel
        {
            UserId = 42,
            FullName = "EVERYDAY Admin",
            Username = "everyday.admin",
            Email = "admin@everyday.local",
            Phone = "09123456789",
            Role = "Admin",
            IsActive = true
        };

        var tokenResult = generator.GenerateToken(user, new[] { "DASHBOARD_VIEW" });

        Assert.False(string.IsNullOrWhiteSpace(tokenResult.AccessToken));
        Assert.Equal("Bearer", tokenResult.TokenType);
        Assert.False(string.IsNullOrWhiteSpace(tokenResult.Jti));

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(tokenResult.AccessToken);

        Assert.Equal("42", jwt.Claims.First(c => c.Type == "user_id").Value);
        Assert.Equal("everyday.admin", jwt.Claims.First(c => c.Type == "username").Value);
        Assert.Equal("Admin", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal(tokenResult.Jti, jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Value.Contains("09123456789"));
    }

    [Fact]
    public void AuthSessionStore_CompletesSingleUseHandoffAndChecksPermissions()
    {
        var store = new AuthSessionStore();
        var loginResponse = new LoginResponseModel
        {
            AccessToken = "token-value",
            ExpiresAt = DateTime.UtcNow.AddMinutes(30),
            User = new AdminUserInfoModel
            {
                UserId = 7,
                FullName = "Staff User",
                Username = "staff01",
                Email = "staff01@everyday.local",
                Role = "Staff",
                IsActive = true
            },
            Role = new AdminRoleInfoModel
            {
                RoleId = 3,
                RoleName = "Staff",
                IsAdminAccess = true
            },
            Permissions = new[] { "DASHBOARD_VIEW", "PRODUCT_VIEW" }
        };

        var handoffKey = store.CreatePendingHandoff(loginResponse);
        var session = store.CompleteHandoff(handoffKey);

        Assert.NotNull(session);
        Assert.Null(store.CompleteHandoff(handoffKey));

        var principal = CustomAuthenticationStateProvider.BuildPrincipal(session!);
        Assert.True(principal.HasPermission("DASHBOARD_VIEW"));
        Assert.True(principal.HasPermission("PRODUCT_VIEW"));
        Assert.False(principal.HasPermission("USER_DELETE"));
    }

    [Fact]
    public void UserValidationPolicy_ValidatesEnglishAndDigitsInputsForCreateAndUpdate()
    {
        var policy = new UserValidationPolicy();

        Assert.False(policy.ValidateCreate(new CreateUserRequestModel
        {
            FullName = "မောင်မောင်",
            Username = "mgmg",
            Email = "mgmg@everyday.local",
            Password = "Secret",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateCreate(new CreateUserRequestModel
        {
            FullName = "Mg Mg",
            Username = "mg mg",
            Email = "mgmg@everyday.local",
            Password = "Secret",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateCreate(new CreateUserRequestModel
        {
            FullName = "Mg Mg",
            Username = "mgmg",
            Email = "mgmg@everyday.local",
            Password = "Secret",
            Phone = "09-123",
            Role = "Staff"
        }).IsSuccess);

        Assert.True(policy.ValidateCreate(new CreateUserRequestModel
        {
            FullName = "Mg Mg",
            Username = "mg.mg_01",
            Email = "mgmg@everyday.local",
            Password = "Secret",
            Phone = "09123456789",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateUpdate(new UpdateUserRequestModel
        {
            UserId = 0,
            FullName = "Mg Mg",
            Email = "mgmg@everyday.local",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateUpdate(new UpdateUserRequestModel
        {
            UserId = 5,
            FullName = "Mg Mg",
            Username = "မြန်မာ",
            Email = "mgmg@everyday.local",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateUpdate(new UpdateUserRequestModel
        {
            UserId = 5,
            FullName = "Mg Mg",
            Username = "mgmg",
            Email = "mgmg@everyday.local",
            Phone = "09abc",
            Role = "Staff"
        }).IsSuccess);

        Assert.False(policy.ValidateUpdate(new UpdateUserRequestModel
        {
            UserId = 5,
            FullName = "Mg Mg",
            Username = "mgmg",
            Email = "mgmg@everyday.local",
            Role = ""
        }).IsSuccess);

        Assert.True(policy.ValidateUpdate(new UpdateUserRequestModel
        {
            UserId = 5,
            FullName = "Mg Mg",
            Username = "mg.mg_01",
            Email = "mgmg@everyday.local",
            Phone = "09123456789",
            Role = "Staff",
            IsActive = true
        }).IsSuccess);
    }

    [Fact]
    public void DevCode_PaginationHelpers_CalculateBoundsAndPagesCorrectly()
    {
        Assert.Equal(1, 0.GetTotalPages(10));
        Assert.Equal(3, 25.GetTotalPages(10));
        Assert.Equal(3, 99.ClampPageNo(25, 10));
        Assert.Equal(1, (-2).ClampPageNo(25, 10));

        Assert.False(1.HasPreviousPage());
        Assert.True(2.HasPreviousPage());
        Assert.True(2.HasNextPage(25, 10));
        Assert.False(3.HasNextPage(25, 10));

        Assert.Equal(0, 1.GetStartItemNumber(10, 0));
        Assert.Equal(0, 1.GetEndItemNumber(10, 0));
        Assert.Equal(11, 2.GetStartItemNumber(10, 25));
        Assert.Equal(20, 2.GetEndItemNumber(10, 25));
        Assert.Equal(25, 3.GetEndItemNumber(10, 25));

        var visible = 5.GetVisiblePageNumbers(totalCount: 100, pageSize: 10, maxVisiblePages: 5);
        Assert.Equal(new[] { 3, 4, 5, 6, 7 }, visible);
    }

    [Fact]
    public void PermissionValidationPolicy_ValidatesRoleAndPermissionIds()
    {
        var policy = new PermissionValidationPolicy();

        Assert.False(policy.ValidateUpdate(null).IsSuccess);
        Assert.False(policy.ValidateUpdate(new UpdateRolePermissionsRequestModel { RoleId = 0 }).IsSuccess);
        Assert.False(policy.ValidateUpdate(new UpdateRolePermissionsRequestModel
        {
            RoleId = 1,
            PermissionIds = new[] { 1, 0 }
        }).IsSuccess);

        Assert.True(policy.ValidateUpdate(new UpdateRolePermissionsRequestModel
        {
            RoleId = 1,
            PermissionIds = new[] { 1, 2, 3 }
        }).IsSuccess);
    }

    [Fact]
    public void PermissionValidationPolicy_AllowsOnlyStaffAndAdminRoles()
    {
        var policy = new PermissionValidationPolicy();

        Assert.True(policy.ValidateManageableRole("Admin").IsSuccess);
        Assert.True(policy.ValidateManageableRole("Staff").IsSuccess);
        Assert.True(policy.ValidateManageableRole("staff").IsSuccess);
        Assert.False(policy.ValidateManageableRole("Customer").IsSuccess);
        Assert.False(policy.ValidateManageableRole("Storefront").IsSuccess);
        Assert.False(policy.ValidateManageableRole("").IsSuccess);
        Assert.False(policy.ValidateManageableRole(null).IsSuccess);
    }

    [Fact]
    public async Task PermissionPolicyProvider_ParsesMultiplePermissionCodes()
    {
        var attribute = new PermissionAttribute("USER_CREATE", "USER_EDIT", "USER_CREATE");
        Assert.Equal(new[] { "USER_CREATE", "USER_EDIT" }, attribute.PermissionCodes);

        var provider = new PermissionPolicyProvider(Options.Create(new Microsoft.AspNetCore.Authorization.AuthorizationOptions()));
        var policy = await provider.GetPolicyAsync(attribute.Policy!);

        Assert.NotNull(policy);
        var requirement = Assert.Single(policy!.Requirements.OfType<PermissionRequirement>());
        Assert.Equal(new[] { "USER_CREATE", "USER_EDIT" }, requirement.PermissionCodes);
    }

    [Fact]
    public void UiNotificationService_PublishesAndDismissesMessages()
    {
        using var notifications = new UiNotificationService();
        notifications.Show(UiNotificationType.Success, "Saved", "User created.", autoDismissMilliseconds: 0);
        notifications.Show(UiNotificationType.Info, "Notice", "Refreshed.", autoDismissMilliseconds: 0);

        Assert.Equal(2, notifications.Items.Count);
        Assert.Equal(UiNotificationType.Success, notifications.Items[0].Type);

        notifications.Dismiss(notifications.Items[0].Id);
        Assert.Single(notifications.Items);

        notifications.Clear();
        Assert.Empty(notifications.Items);
    }
}
