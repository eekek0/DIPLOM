using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Api;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Services;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/events/{eventId:guid}/album")]
public sealed class EventAlbumController : ControllerBase
{
    private readonly EventPortalService _events;
    private readonly IObjectStorage _storage;
    private readonly AppDbContext _db;

    public EventAlbumController(EventPortalService events, IObjectStorage storage, AppDbContext db)
    {
        _events = events;
        _storage = storage;
        _db = db;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid eventId, CancellationToken cancellationToken)
    {
        Task<string> Presign(string key) =>
            _storage.PresignedGetUrlAsync(key, TimeSpan.FromHours(2), cancellationToken);
        var a = await _events.GetAlbumForEventAsync(eventId, Presign, cancellationToken).ConfigureAwait(false);
        return a is null ? NotFound() : Ok(a);
    }

    [HttpPost("photos")]
    [Authorize]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> UploadPhoto(Guid eventId, IFormFile file, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var settings = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken)
            .ConfigureAwait(false);
        await using var stream = file.OpenReadStream();
        var (ok, err) = await _events.AddPhotoAsync(eventId, uid, stream, file.ContentType, file.FileName, settings,
            cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpPost("photos/batch")]
    [Authorize]
    [RequestSizeLimit(524_288_000)]
    public async Task<IActionResult> UploadBatch(Guid eventId, [FromForm] List<IFormFile> files,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var settings = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken)
            .ConfigureAwait(false);
        foreach (var file in files)
        {
            await using var stream = file.OpenReadStream();
            var (ok, err) = await _events.AddPhotoAsync(eventId, uid, stream, file.ContentType, file.FileName, settings,
                cancellationToken).ConfigureAwait(false);
            if (!ok)
                return BadRequest(new { error = err, file = file.FileName });
        }

        return NoContent();
    }

    [HttpDelete("photos/{photoId:guid}")]
    [Authorize]
    public async Task<IActionResult> DeletePhoto(Guid eventId, Guid photoId, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var isLeader = User.IsInRole(Roles.VolunteerLeader);
        var (ok, err) = await _events.DeletePhotoAsync(eventId, photoId, uid, isLeader, cancellationToken)
            .ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }
}
