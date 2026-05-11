using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Api;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/admin")]
[Authorize(Roles = Roles.Administrator)]
public sealed class AdminController : ControllerBase
{
    private readonly AdminPortalService _admin;

    public AdminController(AdminPortalService admin) => _admin = admin;

    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken cancellationToken) =>
        Ok(await _admin.ListUsersAsync(cancellationToken).ConfigureAwait(false));

    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(string id, CancellationToken cancellationToken)
    {
        var u = await _admin.GetUserAsync(id, cancellationToken).ConfigureAwait(false);
        return u is null ? NotFound() : Ok(u);
    }

    public sealed record RolesPatch(IReadOnlyList<string> Roles);

    [HttpPatch("users/{id}/roles")]
    public async Task<IActionResult> PatchUserRoles(string id, [FromBody] RolesPatch req,
        CancellationToken cancellationToken)
    {
        var actor = User.Id()!;
        var (ok, err) = await _admin.UpdateRolesAsync(actor, id, req.Roles, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    public sealed record StatusPatch(bool Blocked);

    [HttpPatch("users/{id}/status")]
    public async Task<IActionResult> PatchUserStatus(string id, [FromBody] StatusPatch req,
        CancellationToken cancellationToken)
    {
        var actor = User.Id()!;
        var (ok, err) = await _admin.SetBlockedAsync(actor, id, req.Blocked, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> Audit(CancellationToken cancellationToken) =>
        Ok(await _admin.ListAuditAsync(cancellationToken).ConfigureAwait(false));

    [HttpGet("settings")]
    public async Task<IActionResult> SettingsGet(CancellationToken cancellationToken) =>
        Ok(await _admin.GetSettingsAsync(cancellationToken).ConfigureAwait(false));

    [HttpPut("settings")]
    public async Task<IActionResult> SettingsPut([FromBody] PortalSettingsDto dto,
        CancellationToken cancellationToken)
    {
        var actor = User.Id()!;
        await _admin.UpdateSettingsAsync(actor, dto, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
