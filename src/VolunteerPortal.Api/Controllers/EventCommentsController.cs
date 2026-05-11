using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Api;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/events/{eventId:guid}/comments")]
public sealed class EventCommentsController : ControllerBase
{
    private readonly EventPortalService _events;

    public EventCommentsController(EventPortalService events) => _events = events;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> List(Guid eventId, CancellationToken cancellationToken) =>
        Ok(await _events.GetCommentsAsync(eventId, cancellationToken).ConfigureAwait(false));

    public sealed record CommentPost(string Body);

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Post(Guid eventId, [FromBody] CommentPost req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err, id) = await _events.AddCommentAsync(eventId, uid, req.Body, cancellationToken)
            .ConfigureAwait(false);
        return ok ? Ok(new { id }) : BadRequest(new { error = err });
    }

    [HttpDelete("{commentId:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid eventId, Guid commentId, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var isLeader = User.IsInRole(Roles.VolunteerLeader);
        var (ok, err) = await _events.DeleteCommentAsync(eventId, commentId, uid, isLeader, cancellationToken)
            .ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }
}
