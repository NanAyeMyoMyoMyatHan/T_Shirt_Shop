using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using T_Shirt_Shop_Api.Authorization;
using T_Shirt_Shop_Domain.Features.Admin.User;
using T_Shirt_Shop_Model.Features.Users;

namespace T_Shirt_Shop_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [Permission("USER_VIEW")]
    [HttpGet]
    public async Task<IActionResult> GetPagedList([FromQuery] GetUsersPagedListRequestModel request)
    {
        var result = await _userService.GetUsersPagedListAsync(request);
        return this.ToActionResult(result);
    }

    [Permission("USER_VIEW", "USER_EDIT")]
    [HttpGet("detail")]
    public async Task<IActionResult> GetDetail([FromQuery] GetUserRequestModel request)
    {
        var result = await _userService.GetUserAsync(request);
        return this.ToActionResult(result);
    }

    [Permission("USER_CREATE", "USER_EDIT")]
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles([FromQuery] GetRolesRequestModel request)
    {
        var result = await _userService.GetActiveRolesAsync(request);
        return this.ToActionResult(result);
    }

    [Permission("USER_CREATE")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserRequestModel request)
    {
        var result = await _userService.CreateUserAsync(request);
        return this.ToActionResult(result);
    }

    [Permission("USER_EDIT")]
    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateUserRequestModel request)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _userService.UpdateUserAsync(request, actingUserId);
        return this.ToActionResult(result);
    }

    [Permission("USER_DELETE")]
    [HttpPost("delete")]
    public async Task<IActionResult> Delete([FromBody] DeleteUserRequestModel request)
    {
        var actingUserId = User.GetAuthenticatedUserId();
        var result = await _userService.DeleteUserAsync(request, actingUserId);
        return this.ToActionResult(result);
    }
}
