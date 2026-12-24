using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Customer_Domain.Features.Customer.Notifications;
using Customer_Model.Features.Notifications;

namespace Customer_Api.Controllers;

[ApiController]
[Route("api/notifications")]
public sealed class CustomerNotificationsController : ControllerBase
{
    private readonly ICustomerNotificationService _notificationService;

    public CustomerNotificationsController(ICustomerNotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [Authorize]
    [HttpPost("subscribe-topic")]
    public async Task<IActionResult> SubscribeToTopic(
        [FromBody] SubscribeNotificationTopicRequestModel request,
        CancellationToken cancellationToken)
    {
        var userId = User.GetAuthenticatedUserId();
        var result = await _notificationService.SubscribeToTopicAsync(userId, request, cancellationToken);
        return this.ToActionResult(result);
    }
}
