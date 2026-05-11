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
[Route("api/v1/news")]
[Authorize(Roles = Roles.VolunteerLeader)]
public sealed class NewsManagementController : ControllerBase
{
    private readonly NewsPortalService _news;
    private readonly IObjectStorage _storage;
    private readonly AppDbContext _db;

    public NewsManagementController(NewsPortalService news, IObjectStorage storage, AppDbContext db)
    {
        _news = news;
        _storage = storage;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        return Ok(await _news.GetLeaderNewsAsync(uid, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("cover-upload")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> UploadCover(IFormFile file, CancellationToken cancellationToken)
    {
        var settings = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken)
            .ConfigureAwait(false);
        if (file.Length > settings.MaxNewsCoverBytes)
            return BadRequest(new { error = "File too large." });
        var key = $"news/covers/{Guid.NewGuid()}-{Path.GetFileName(file.FileName)}";
        await using var s = file.OpenReadStream();
        await _storage.PutObjectAsync(key, s, file.ContentType, cancellationToken).ConfigureAwait(false);
        return Ok(new { objectKey = key });
    }

    public sealed record NewsCreateRequest(string Title, string? Summary, string ArticleUrl, bool Publish,
        string? CoverObjectKey);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] NewsCreateRequest req, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var upsert = new NewsUpsertRequest(req.Title, req.Summary, req.ArticleUrl, req.Publish, req.CoverObjectKey);
        var (ok, err, id) = await _news.CreateAsync(uid, upsert, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(new { id }) : BadRequest(new { error = err });
    }

    public sealed record NewsPatchRequest(string Title, string? Summary, string ArticleUrl, bool Publish,
        string? CoverObjectKey);

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Patch(Guid id, [FromBody] NewsPatchRequest req,
        CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var upsert = new NewsUpsertRequest(req.Title, req.Summary, req.ArticleUrl, req.Publish, req.CoverObjectKey);
        var (ok, err) = await _news.UpdateAsync(id, uid, upsert, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var uid = User.Id()!;
        var (ok, err) = await _news.DeleteAsync(id, uid, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }
}
