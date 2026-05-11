using VolunteerPortal.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/me")]
[Authorize]
public sealed class MeController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly AppDbContext _db;

    public MeController(UserManager<ApplicationUser> users, AppDbContext db)
    {
        _users = users;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var id = User.Id();
        if (string.IsNullOrEmpty(id))
            return Unauthorized();
        var u = await _users.FindByIdAsync(id).ConfigureAwait(false);
        if (u is null)
            return NotFound();
        var roles = await _users.GetRolesAsync(u).ConfigureAwait(false);
        return Ok(new
        {
            u.Id,
            u.Email,
            u.FirstName,
            u.LastName,
            u.Patronymic,
            u.UserType,
            u.StudentBookNumber,
            u.GroupName,
            u.EmployeePhone,
            u.EmployeePosition,
            roles
        });
    }

    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        var id = User.Id();
        var u = await _users.FindByIdAsync(id!).ConfigureAwait(false);
        if (u is null)
            return NotFound();
        return Ok(new
        {
            u.FirstName,
            u.LastName,
            u.Patronymic,
            u.GroupName,
            u.VolunteerAbout,
            u.VolunteerSkills,
            u.VolunteerActivityState,
            u.AvatarObjectKey
        });
    }

    public sealed record ProfilePatch(string? FirstName, string? LastName, string? Patronymic, string? GroupName,
        string? VolunteerAbout, string? VolunteerSkills);

    [HttpPatch("profile")]
    public async Task<IActionResult> PatchProfile([FromBody] ProfilePatch req, CancellationToken cancellationToken)
    {
        var id = User.Id();
        var u = await _users.FindByIdAsync(id!).ConfigureAwait(false);
        if (u is null)
            return NotFound();
        if (req.FirstName is not null) u.FirstName = req.FirstName;
        if (req.LastName is not null) u.LastName = req.LastName;
        if (req.Patronymic is not null) u.Patronymic = req.Patronymic;
        if (req.GroupName is not null) u.GroupName = req.GroupName;
        if (req.VolunteerAbout is not null) u.VolunteerAbout = req.VolunteerAbout;
        if (req.VolunteerSkills is not null) u.VolunteerSkills = req.VolunteerSkills;
        await _users.UpdateAsync(u).ConfigureAwait(false);
        return NoContent();
    }

    public sealed record ActivityPatch(VolunteerActivityState State);

    [HttpPatch("volunteer-activity")]
    public async Task<IActionResult> PatchActivity([FromBody] ActivityPatch req, CancellationToken cancellationToken)
    {
        var id = User.Id();
        var u = await _users.FindByIdAsync(id!).ConfigureAwait(false);
        if (u is null)
            return NotFound();
        u.VolunteerActivityState = req.State;
        await _users.UpdateAsync(u).ConfigureAwait(false);
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken cancellationToken)
    {
        var id = User.Id();
        var items = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == id)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Select(n => new { n.Id, n.Title, n.Body, n.Read, n.CreatedAtUtc, n.ReportId })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    public sealed record NotificationReadPatch(bool Read);

    [HttpPatch("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkNotificationRead(Guid id, [FromBody] NotificationReadPatch req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id();
        var n = await _db.Notifications.FirstOrDefaultAsync(
            x => x.Id == id && x.UserId == uid, cancellationToken).ConfigureAwait(false);
        if (n is null)
            return NotFound();
        n.Read = req.Read;
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return NoContent();
    }
}
