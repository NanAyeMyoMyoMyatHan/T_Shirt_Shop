using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Shared;

namespace T_Shirt_Shop_Api.Controllers;

internal static class ControllerResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result);
        }

        return result.FailureReason switch
        {
            ResultFailureReason.InvalidCredentials => controller.Unauthorized(result),
            ResultFailureReason.Unauthorized => controller.StatusCode(StatusCodes.Status403Forbidden, result),
            ResultFailureReason.Locked => controller.StatusCode(StatusCodes.Status403Forbidden, result),
            ResultFailureReason.Conflict => controller.Conflict(result),
            _ => result.Type switch
            {
                Result<T>.EnumRespType.NotFound => controller.NotFound(result),
                Result<T>.EnumRespType.ValidationError => controller.BadRequest(result),
                Result<T>.EnumRespType.BadRequest => controller.BadRequest(result),
                Result<T>.EnumRespType.InvalidData => controller.BadRequest(result),
                Result<T>.EnumRespType.DuplicateRecord => controller.Conflict(result),
                Result<T>.EnumRespType.SystemError => controller.StatusCode(StatusCodes.Status500InternalServerError, result),
                _ => controller.BadRequest(result)
            }
        };
    }

    public static int GetAuthenticatedUserId(this ClaimsPrincipal user)
    {
        var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? user.FindFirstValue("user_id")
                          ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(userIdClaim, out var userId) && userId > 0 ? userId : 0;
    }

    public static string GetTokenJti(this ClaimsPrincipal user)
    {
        return user.FindFirstValue(JwtRegisteredClaimNames.Jti) ?? string.Empty;
    }

    public static DateTime GetTokenExpiryUtc(this ClaimsPrincipal user)
    {
        var expClaim = user.FindFirstValue(JwtRegisteredClaimNames.Exp);
        if (long.TryParse(expClaim, out var unixSeconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
        }

        return DateTime.UtcNow.AddMinutes(30);
    }
}
