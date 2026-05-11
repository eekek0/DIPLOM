using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Infrastructure.Services;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[AllowAnonymous]
public sealed class PublicEventsController : ControllerBase
{
    private readonly EventPortalService _events;

    public PublicEventsController(EventPortalService events) => _events = events;

    [HttpGet("api/v1/public/events")]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await _events.GetPublishedEventsAsync(cancellationToken).ConfigureAwait(false));

    [HttpGet("api/v1/public/events/{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var e = await _events.GetPublishedEventAsync(id, cancellationToken).ConfigureAwait(false);
        return e is null ? NotFound() : Ok(e);
    }
}

[ApiController]
[AllowAnonymous]
public sealed class PublicDirectoryController : ControllerBase
{
    private readonly DirectoryService _directory;
    private readonly IObjectStorage _storage;

    public PublicDirectoryController(DirectoryService directory, IObjectStorage storage)
    {
        _directory = directory;
        _storage = storage;
    }

    [HttpGet("api/v1/public/directory/users")]
    public async Task<IActionResult> Users(CancellationToken cancellationToken)
    {
        async Task<string?> Presign(string? key)
        {
            if (string.IsNullOrEmpty(key))
                return null;
            return await _storage.PresignedGetUrlAsync(key, TimeSpan.FromHours(2), cancellationToken)
                .ConfigureAwait(false);
        }

        var r = await _directory.GetDirectoryAsync(User, Presign, cancellationToken).ConfigureAwait(false);
        return Ok(r);
    }
}

[ApiController]
[AllowAnonymous]
public sealed class PublicAlbumsController : ControllerBase
{
    private readonly EventPortalService _events;
    private readonly IObjectStorage _storage;

    public PublicAlbumsController(EventPortalService events, IObjectStorage storage)
    {
        _events = events;
        _storage = storage;
    }

    [HttpGet("api/v1/public/albums")]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        Task<string> Presign(string key) =>
            _storage.PresignedGetUrlAsync(key, TimeSpan.FromHours(2), cancellationToken);
        return Ok(await _events.ListPublicAlbumsAsync(Presign, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("api/v1/public/albums/{albumId:guid}")]
    public async Task<IActionResult> Get(Guid albumId, CancellationToken cancellationToken)
    {
        Task<string> Presign(string key) =>
            _storage.PresignedGetUrlAsync(key, TimeSpan.FromHours(2), cancellationToken);
        var a = await _events.GetPublicAlbumByIdAsync(albumId, Presign, cancellationToken).ConfigureAwait(false);
        return a is null ? NotFound() : Ok(a);
    }
}

[ApiController]
[AllowAnonymous]
public sealed class PublicNewsController : ControllerBase
{
    private readonly NewsPortalService _news;

    public PublicNewsController(NewsPortalService news) => _news = news;

    [HttpGet("api/v1/public/news")]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await _news.GetPublishedAsync(cancellationToken).ConfigureAwait(false));
}

[ApiController]
[AllowAnonymous]
public sealed class PublicDonationsController : ControllerBase
{
    private readonly DonationPortalService _donations;

    public PublicDonationsController(DonationPortalService donations) => _donations = donations;

    [HttpGet("api/v1/public/donations/campaigns")]
    public async Task<IActionResult> Campaigns(CancellationToken cancellationToken) =>
        Ok(await _donations.GetPublicCampaignsAsync(cancellationToken).ConfigureAwait(false));

    [HttpGet("api/v1/public/donations/campaigns/{id:guid}")]
    public async Task<IActionResult> Campaign(Guid id, CancellationToken cancellationToken)
    {
        var c = await _donations.GetPublicCampaignAsync(id, cancellationToken).ConfigureAwait(false);
        return c is null ? NotFound() : Ok(c);
    }
}
