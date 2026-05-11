using VolunteerPortal.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/events")]
[Authorize(Roles = Roles.VolunteerLeader)]
public sealed class EventsLeaderController : ControllerBase
{
    private readonly EventPortalService _events;

    public EventsLeaderController(EventPortalService events) => _events = events;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        return Ok(await _events.GetLeaderEventsAsync(uid, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var e = await _events.GetEventEntityForLeaderAsync(id, uid, cancellationToken).ConfigureAwait(false);
        if (e is null)
            return NotFound();
        return Ok(MapDetail(e));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] EventUpsertRequest req, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (id, err) = await _events.CreateEventAsync(uid, req, cancellationToken).ConfigureAwait(false);
        return err is null ? CreatedAtAction(nameof(Get), new { id }, new { id }) : BadRequest(new { error = err });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] EventUpsertRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.UpdateEventAsync(id, uid, req, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.PublishAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("{id:guid}/unpublish")]
    public async Task<IActionResult> Unpublish(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.UnpublishAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.CancelAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpGet("{id:guid}/participants")]
    public async Task<IActionResult> Participants(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var list = await _events.GetParticipantsAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return Ok(list);
    }

    public sealed record CloseEventRequest(Dictionary<string, bool>? Attendance);

    [HttpPost("{id:guid}/close")]
    public async Task<IActionResult> Close(Guid id, [FromBody] CloseEventRequest? body,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.CloseEventAsync(id, uid, body?.Attendance, cancellationToken)
            .ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpDelete("{id:guid}/participants/{userId}")]
    public async Task<IActionResult> RemoveParticipant(Guid id, string userId,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _events.LeaderRemoveParticipantAsync(id, uid, userId, cancellationToken)
            .ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    private static object MapDetail(EventEntity e) => new
    {
        e.Id,
        e.Title,
        e.Description,
        e.Place,
        e.StartAtUtc,
        e.EndAtUtc,
        e.Status,
        e.NoRewards,
        e.ExpectedVolunteersInfo,
        Rewards = e.Rewards.OrderBy(r => r.SortOrder).Select(r => new RewardDto(r.Id, r.Text)),
        Requirements = e.Requirements.OrderBy(r => r.SortOrder).Select(r => new RequirementDto(r.Id, r.Text))
    };
}
