using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class NewsPortalService
{
    private readonly AppDbContext _db;
    private readonly IObjectStorage _storage;

    public NewsPortalService(AppDbContext db, IObjectStorage storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<IReadOnlyList<NewsListItemDto>> GetPublishedAsync(CancellationToken ct)
    {
        var items = await _db.NewsItems.AsNoTracking()
            .Where(n => n.Status == NewsStatus.Published)
            .OrderByDescending(n => n.PublishedAtUtc)
            .ToListAsync(ct).ConfigureAwait(false);

        var list = new List<NewsListItemDto>();
        foreach (var n in items)
        {
            string? cover = null;
            if (!string.IsNullOrEmpty(n.CoverObjectKey))
                cover = await _storage.PresignedGetUrlAsync(n.CoverObjectKey, TimeSpan.FromHours(1), ct)
                    .ConfigureAwait(false);
            list.Add(new NewsListItemDto(n.Id, n.Title, n.Summary, n.ArticleUrl, n.PublishedAtUtc ?? n.CreatedAtUtc,
                cover));
        }

        return list;
    }

    public async Task<IReadOnlyList<NewsListItemDto>> GetLeaderNewsAsync(string leaderId, CancellationToken ct)
    {
        var rows = await _db.NewsItems.AsNoTracking()
            .Where(n => n.CreatedByUserId == leaderId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .ToListAsync(ct).ConfigureAwait(false);
        return rows.Select(n => new NewsListItemDto(n.Id, n.Title, n.Summary, n.ArticleUrl,
            n.PublishedAtUtc ?? n.CreatedAtUtc, n.CoverObjectKey)).ToList();
    }

    public async Task<(bool ok, string? error, Guid? id)> CreateAsync(string leaderId, NewsUpsertRequest req,
        CancellationToken ct)
    {
        var n = new NewsItemEntity
        {
            Id = Guid.NewGuid(),
            Title = req.Title.Trim(),
            Summary = req.Summary,
            ArticleUrl = req.ArticleUrl.Trim(),
            Status = req.Publish ? NewsStatus.Published : NewsStatus.Draft,
            PublishedAtUtc = req.Publish ? DateTimeOffset.UtcNow : null,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = leaderId,
            CoverObjectKey = req.CoverObjectKey
        };
        _db.NewsItems.Add(n);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null, n.Id);
    }

    public async Task<(bool ok, string? error)> UpdateAsync(Guid id, string leaderId, NewsUpsertRequest req,
        CancellationToken ct)
    {
        var n = await _db.NewsItems.FirstOrDefaultAsync(x => x.Id == id && x.CreatedByUserId == leaderId, ct)
            .ConfigureAwait(false);
        if (n is null)
            return (false, "Not found.");
        n.Title = req.Title.Trim();
        n.Summary = req.Summary;
        n.ArticleUrl = req.ArticleUrl.Trim();
        if (req.CoverObjectKey is not null)
            n.CoverObjectKey = req.CoverObjectKey;
        if (req.Publish && n.Status == NewsStatus.Draft)
        {
            n.Status = NewsStatus.Published;
            n.PublishedAtUtc = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> DeleteAsync(Guid id, string leaderId, CancellationToken ct)
    {
        var n = await _db.NewsItems.FirstOrDefaultAsync(x => x.Id == id && x.CreatedByUserId == leaderId, ct)
            .ConfigureAwait(false);
        if (n is null)
            return (false, "Not found.");
        if (!string.IsNullOrEmpty(n.CoverObjectKey))
            await _storage.RemoveObjectAsync(n.CoverObjectKey, ct).ConfigureAwait(false);
        _db.NewsItems.Remove(n);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }
}

public sealed record NewsListItemDto(Guid Id, string Title, string? Summary, string ArticleUrl,
    DateTimeOffset DisplayDate, string? CoverUrlOrKey);

public sealed record NewsUpsertRequest(string Title, string? Summary, string ArticleUrl, bool Publish,
    string? CoverObjectKey);
