using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Api;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/donations/campaigns")]
public sealed class DonationsManagementController : ControllerBase
{
    private readonly DonationPortalService _donations;

    public DonationsManagementController(DonationPortalService donations) => _donations = donations;

    [HttpPost]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Create([FromBody] DonationCampaignUpsertRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err, id) = await _donations.CreateCampaignAsync(uid, req, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(new { id }) : BadRequest(new { error = err });
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Patch(Guid id, [FromBody] DonationCampaignUpsertRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _donations.UpdateCampaignAsync(id, uid, req, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("{id:guid}/close")]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Close(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _donations.CloseCampaignAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPut("{id:guid}/needs")]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Needs(Guid id, [FromBody] List<string> needs, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _donations.ReplaceNeedsAsync(id, uid, needs, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("{id:guid}/in-kind-pledges")]
    [Authorize]
    public async Task<IActionResult> Pledge(Guid id, [FromBody] InKindPledgeRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _donations.AddPledgeAsync(id, uid, req, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpGet("{id:guid}/in-kind-pledges")]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Pledges(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        return Ok(await _donations.GetPledgesForLeaderAsync(id, uid, cancellationToken).ConfigureAwait(false));
    }
}
