using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Api;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public sealed class ReportsController : ControllerBase
{
    private readonly ReportPortalService _reports;
    private readonly AppDbContext _db;

    public ReportsController(ReportPortalService reports, AppDbContext db)
    {
        _reports = reports;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        if (User.IsInRole(Roles.VolunteerLeader))
            return Ok(await _reports.ListReportsForLeaderAsync(uid, cancellationToken).ConfigureAwait(false));
        if (User.IsInRole(Roles.AcademicStaff))
            return Ok(await _reports.ListReportsForAcademicAsync(uid, cancellationToken).ConfigureAwait(false));
        return Forbid();
    }

    public sealed record ReportCreateRequest(string? Title);

    [HttpPost]
    [Authorize(Roles = Roles.VolunteerLeader)]
    public async Task<IActionResult> Create([FromBody] ReportCreateRequest req, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var settings = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken)
            .ConfigureAwait(false);
        var (ok, err, id) = await _reports.GenerateReportAsync(uid, req.Title ?? "Отчёт", settings, cancellationToken)
            .ConfigureAwait(false);
        return ok ? Ok(new { id }) : BadRequest(new { error = err });
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var isLeader = User.IsInRole(Roles.VolunteerLeader);
        var isAcademic = User.IsInRole(Roles.AcademicStaff);
        var (stream, fileName, err) =
            await _reports.DownloadReportAsync(id, uid, isLeader, isAcademic, cancellationToken)
                .ConfigureAwait(false);
        if (err is not null)
            return BadRequest(new { error = err });
        return File(stream!, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
