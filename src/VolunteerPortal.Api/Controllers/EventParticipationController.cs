using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Api;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/events/{eventId:guid}/participation")]
[Authorize]
public sealed class EventParticipationController : ControllerBase
{
    private readonly EventPortalService _events;

    public EventParticipationController(EventPortalService events) => _events = events;

    public sealed record JoinRequest(IReadOnlyList<Guid> RequirementIds);

    [HttpPost]
    public async Task<IActionResult> Join(Guid eventId, [FromBody] JoinRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.JoinAsync(eventId, uid, req.RequirementIds, cancellationToken)
            .ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpDelete]
    public async Task<IActionResult> Leave(Guid eventId, [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.LeaveAsync(eventId, uid, reason, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }
}
