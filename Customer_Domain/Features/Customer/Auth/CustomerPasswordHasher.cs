using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using T_Shirt_Shop_Database.AppDbContextModels;

namespace Customer_Domain.Features.Customer.Auth;

public static class CustomerPasswordHasher
{
    private static readonly PasswordHasher<TblUser> PasswordHasher = new(Options.Create(new PasswordHasherOptions
    {
        IterationCount = 600_000
    }));

    public static string HashPassword(TblUser user, string password)
    {
        return PasswordHasher.HashPassword(user, password);
    }

    public static PasswordVerificationResult VerifyPassword(TblUser user, string providedPassword)
    {
        return PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, providedPassword);
    }
}
