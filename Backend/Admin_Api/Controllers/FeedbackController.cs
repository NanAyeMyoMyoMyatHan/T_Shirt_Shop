using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Admin_Domain.Features.Admin.Feedback;
using Admin_Model.Features.Feedback;

namespace Admin_Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin/feedback")]
public sealed class FeedbackController : ControllerBase
{
    private readonly IFeedbackService _feedbackService;

    public FeedbackController(IFeedbackService feedbackService)
    {
        _feedbackService = feedbackService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPagedList(
        [FromQuery] GetFeedbackPagedListRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _feedbackService.GetPagedListAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPut("status")]
    public async Task<IActionResult> UpdateStatus(
        [FromBody] UpdateFeedbackStatusRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await _feedbackService.UpdateStatusAsync(request, cancellationToken);
        return this.ToActionResult(result);
    }
}
