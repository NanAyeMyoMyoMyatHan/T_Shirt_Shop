using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Domain.Features.Admin.Notification;
using Admin_Model.Features.Notifications;

namespace Admin_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly IFirebaseNotificationService _notificationService;

    public NotificationsController(IFirebaseNotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet("customers")]
    public async Task<IActionResult> GetTargetCustomers(
        [FromQuery] GetNotificationCustomersRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _notificationService.GetTargetCustomersAsync(cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("send-to-device")]
    public async Task<IActionResult> SendToDevice(
        [FromBody] SendNotificationToDeviceRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _notificationService.SendToDeviceAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("send-to-topic")]
    public async Task<IActionResult> SendToTopic(
        [FromBody] SendNotificationToTopicRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _notificationService.SendToTopicAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("send-to-user")]
    public async Task<IActionResult> SendToUser(
        [FromBody] SendNotificationToUserRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _notificationService.SendToUserAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
