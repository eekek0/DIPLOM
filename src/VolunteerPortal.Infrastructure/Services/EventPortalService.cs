using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Application.Business;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class EventPortalService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IObjectStorage _storage;

    public EventPortalService(AppDbContext db, UserManager<ApplicationUser> users, IObjectStorage storage)
    {
        _db = db;
        _users = users;
        _storage = storage;
    }

    public async Task<IReadOnlyList<PublicEventSummaryDto>> GetPublishedEventsAsync(CancellationToken ct)
    {
        var list = await _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published)
            .OrderBy(e => e.StartAtUtc)
            .Select(e => new PublicEventSummaryDto(e.Id, e.Title, e.StartAtUtc, e.EndAtUtc, e.Place))
            .ToListAsync(ct).ConfigureAwait(false);
        return list;
    }

    public async Task<PublicEventDetailDto?> GetPublishedEventAsync(Guid id, CancellationToken ct)
    {
        var e = await _db.Events.AsNoTracking()
            .Include(x => x.Rewards)
            .Include(x => x.Requirements)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == EventStatus.Published, ct).ConfigureAwait(false);
        if (e is null)
            return null;

        var count = await _db.EventParticipations.CountAsync(
            p => p.EventId == id && p.CancelledAtUtc == null, ct).ConfigureAwait(false);

        return new PublicEventDetailDto(
            e.Id,
            e.Title,
            e.Description,
            e.Place,
            e.StartAtUtc,
            e.EndAtUtc,
            e.NoRewards,
            e.ExpectedVolunteersInfo,
            e.Rewards.OrderBy(r => r.SortOrder).Select(r => new RewardDto(r.Id, r.Text)).ToList(),
            e.Requirements.OrderBy(r => r.SortOrder).Select(r => new RequirementDto(r.Id, r.Text)).ToList(),
            count);
    }

    public async Task<IReadOnlyList<EventLeaderDto>> GetLeaderEventsAsync(string leaderUserId, CancellationToken ct)
    {
        return await _db.Events.AsNoTracking()
            .Where(e => e.CreatedByUserId == leaderUserId)
            .OrderByDescending(e => e.StartAtUtc)
            .Select(e => new EventLeaderDto(e.Id, e.Title, e.Status, e.StartAtUtc, e.EndAtUtc))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<EventEntity?> GetEventEntityForLeaderAsync(Guid id, string leaderUserId, CancellationToken ct) =>
        await _db.Events
            .Include(e => e.Rewards)
            .Include(e => e.Requirements)
            .FirstOrDefaultAsync(e => e.Id == id && e.CreatedByUserId == leaderUserId, ct).ConfigureAwait(false);

    public async Task<EventEntity?> GetEventEntityByIdAsync(Guid id, CancellationToken ct) =>
        await _db.Events
            .Include(e => e.Rewards)
            .Include(e => e.Requirements)
            .FirstOrDefaultAsync(e => e.Id == id, ct).ConfigureAwait(false);

    public async Task<(Guid id, string? error)> CreateEventAsync(string leaderUserId, EventUpsertRequest req,
        CancellationToken ct)
    {
        var ev = new EventEntity
        {
            Id = Guid.NewGuid(),
            Title = req.Title.Trim(),
            Description = req.Description,
            Place = req.Place,
            StartAtUtc = req.StartAtUtc,
            EndAtUtc = req.EndAtUtc,
            Status = EventStatus.Draft,
            NoRewards = req.NoRewards,
            ExpectedVolunteersInfo = req.ExpectedVolunteersInfo,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = leaderUserId
        };
        AddRewardsAndRequirements(ev, req);
        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (ev.Id, null);
    }

    public async Task<(bool ok, string? error)> UpdateEventAsync(Guid id, string leaderUserId, EventUpsertRequest req,
        CancellationToken ct)
    {
        var ev = await _db.Events
            .Include(e => e.Rewards)
            .Include(e => e.Requirements)
            .FirstOrDefaultAsync(e => e.Id == id && e.CreatedByUserId == leaderUserId, ct).ConfigureAwait(false);
        if (ev is null)
            return (false, "Not found.");
        if (ev.Status is EventStatus.Closed or EventStatus.Cancelled)
            return (false, "Cannot edit closed or cancelled event.");

        ev.Title = req.Title.Trim();
        ev.Description = req.Description;
        ev.Place = req.Place;
        ev.StartAtUtc = req.StartAtUtc;
        ev.EndAtUtc = req.EndAtUtc;
        ev.NoRewards = req.NoRewards;
        ev.ExpectedVolunteersInfo = req.ExpectedVolunteersInfo;

        _db.EventRewards.RemoveRange(ev.Rewards);
        _db.EventRequirements.RemoveRange(ev.Requirements);
        ev.Rewards.Clear();
        ev.Requirements.Clear();
        AddRewardsAndRequirements(ev, req);

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    private static void AddRewardsAndRequirements(EventEntity ev, EventUpsertRequest req)
    {
        var ro = 0;
        foreach (var line in req.RewardLines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            ev.Rewards.Add(new EventRewardEntity
            {
                Id = Guid.NewGuid(),
                Text = line.Trim(),
                SortOrder = ro++
            });
        }

        var rq = 0;
        foreach (var line in req.RequirementLines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            ev.Requirements.Add(new EventRequirementEntity
            {
                Id = Guid.NewGuid(),
                Text = line.Trim(),
                SortOrder = rq++
            });
        }
    }

    public async Task<(bool ok, string? error)> PublishAsync(Guid id, string leaderUserId, CancellationToken ct) =>
        await SetStatusAsync(id, leaderUserId, EventStatus.Published, ct);

    public async Task<(bool ok, string? error)> UnpublishAsync(Guid id, string leaderUserId, CancellationToken ct) =>
        await SetStatusAsync(id, leaderUserId, EventStatus.Draft, ct);

    public async Task<(bool ok, string? error)> CancelAsync(Guid id, string leaderUserId, CancellationToken ct) =>
        await SetStatusAsync(id, leaderUserId, EventStatus.Cancelled, ct);

    private async Task<(bool ok, string? error)> SetStatusAsync(Guid id, string leaderUserId, EventStatus status,
        CancellationToken ct)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == id && e.CreatedByUserId == leaderUserId, ct)
            .ConfigureAwait(false);
        if (ev is null)
            return (false, "Not found.");
        if (ev.Status == EventStatus.Closed)
            return (false, "Event is closed.");
        ev.Status = status;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<IReadOnlyList<ParticipantDto>> GetParticipantsAsync(Guid eventId, string leaderUserId,
        CancellationToken ct)
    {
        var ok = await _db.Events.AnyAsync(e => e.Id == eventId && e.CreatedByUserId == leaderUserId, ct)
            .ConfigureAwait(false);
        if (!ok)
            return Array.Empty<ParticipantDto>();

        var parts = await _db.EventParticipations.AsNoTracking()
            .Where(p => p.EventId == eventId && p.CancelledAtUtc == null)
            .Join(_db.Users.AsNoTracking(), p => p.UserId, u => u.Id, (p, u) => new ParticipantDto(
                p.UserId,
                u.FirstName,
                u.LastName,
                u.GroupName,
                p.Attended))
            .ToListAsync(ct).ConfigureAwait(false);
        return parts;
    }

    public async Task<(bool ok, string? error)> JoinAsync(Guid eventId, string userId, IReadOnlyList<Guid> requirementIds,
        CancellationToken ct)
    {
        var ev = await _db.Events
            .Include(e => e.Requirements)
            .FirstOrDefaultAsync(e => e.Id == eventId, ct).ConfigureAwait(false);
        if (ev is null)
            return (false, "Event not found.");
        if (ev.Status != EventStatus.Published)
            return (false, "Event is not open for participation.");

        var user = await _users.FindByIdAsync(userId).ConfigureAwait(false);
        if (user is null || user.IsBlocked)
            return (false, "User invalid.");
        if (user.UserType != UserType.Student || !await _users.IsInRoleAsync(user, Roles.Volunteer).ConfigureAwait(false))
            return (false, "Only student volunteers can join.");

        if (ev.Requirements.Count == 0 && requirementIds.Count > 0)
            return (false, "This event has no requirement checklist.");

        if (ev.Requirements.Count > 0)
        {
            var set = requirementIds.ToHashSet();
            if (set.Count != ev.Requirements.Count || ev.Requirements.Any(r => !set.Contains(r.Id)))
                return (false, "All requirements must be confirmed.");
        }

        var existing = await _db.EventParticipations.FirstOrDefaultAsync(p => p.EventId == eventId && p.UserId == userId, ct)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            if (existing.CancelledAtUtc is null)
                return (false, "Already participating.");
            existing.CancelledAtUtc = null;
            existing.CancelReason = null;
            existing.JoinedAtUtc = DateTimeOffset.UtcNow;
            existing.Attended = null;
            _db.ParticipationRequirements.RemoveRange(
                await _db.ParticipationRequirements.Where(x => x.EventParticipationId == existing.Id)
                    .ToListAsync(ct).ConfigureAwait(false));
        }
        else
        {
            existing = new EventParticipationEntity
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                UserId = userId,
                JoinedAtUtc = DateTimeOffset.UtcNow,
                Attended = null
            };
            _db.EventParticipations.Add(existing);
        }

        foreach (var rid in requirementIds)
        {
            _db.ParticipationRequirements.Add(new ParticipationRequirementEntity
            {
                EventParticipationId = existing.Id,
                EventRequirementId = rid
            });
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> LeaveAsync(Guid eventId, string userId, string? reason,
        CancellationToken ct)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct).ConfigureAwait(false);
        if (ev is null)
            return (false, "Event not found.");
        if (ev.Status == EventStatus.Closed || ev.Status == EventStatus.Cancelled)
            return (false, "Cannot leave this event.");

        var part = await _db.EventParticipations.FirstOrDefaultAsync(
            p => p.EventId == eventId && p.UserId == userId && p.CancelledAtUtc == null, ct).ConfigureAwait(false);
        if (part is null)
            return (false, "Not participating.");

        if (!EventParticipationRules.CanSelfCancel(ev.StartAtUtc, DateTimeOffset.UtcNow))
            return (false, "Self-cancellation is only allowed at least 2 hours before start.");

        part.CancelledAtUtc = DateTimeOffset.UtcNow;
        part.CancelReason = reason;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> LeaderRemoveParticipantAsync(Guid eventId, string leaderUserId,
        string targetUserId, CancellationToken ct)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == eventId && e.CreatedByUserId == leaderUserId, ct)
            .ConfigureAwait(false);
        if (ev is null)
            return (false, "Not found.");

        var part = await _db.EventParticipations.FirstOrDefaultAsync(
            p => p.EventId == eventId && p.UserId == targetUserId && p.CancelledAtUtc == null, ct).ConfigureAwait(false);
        if (part is null)
            return (false, "Participant not found.");

        part.CancelledAtUtc = DateTimeOffset.UtcNow;
        part.CancelReason = "Removed by leader.";
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> CloseEventAsync(Guid eventId, string leaderUserId,
        IReadOnlyDictionary<string, bool>? attendanceByUserId, CancellationToken ct)
    {
        var ev = await _db.Events
            .Include(e => e.Participations)
            .FirstOrDefaultAsync(e => e.Id == eventId && e.CreatedByUserId == leaderUserId, ct).ConfigureAwait(false);
        if (ev is null)
            return (false, "Not found.");
        if (ev.Status != EventStatus.Published)
            return (false, "Only published events can be closed.");

        var active = ev.Participations.Where(p => p.CancelledAtUtc == null).ToList();
        foreach (var p in active)
        {
            var attended = true;
            if (attendanceByUserId is not null &&
                attendanceByUserId.TryGetValue(p.UserId, out var a))
                attended = a;
            p.Attended = attended;
        }

        ev.Status = EventStatus.Closed;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<IReadOnlyList<CommentDto>> GetCommentsAsync(Guid eventId, CancellationToken ct)
    {
        return await _db.EventComments.AsNoTracking()
            .Where(c => c.EventId == eventId)
            .OrderBy(c => c.CreatedAtUtc)
            .Join(_db.Users.AsNoTracking(), c => c.AuthorUserId, u => u.Id,
                (c, u) => new CommentDto(c.Id, $"{u.LastName} {u.FirstName}", c.Body, c.CreatedAtUtc))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error, Guid? id)> AddCommentAsync(Guid eventId, string userId, string body,
        CancellationToken ct)
    {
        var evExists = await _db.Events.AnyAsync(e => e.Id == eventId, ct).ConfigureAwait(false);
        if (!evExists)
            return (false, "Event not found.", null);

        var c = new EventCommentEntity
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            AuthorUserId = userId,
            Body = body.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        _db.EventComments.Add(c);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null, c.Id);
    }

    public async Task<(bool ok, string? error)> DeleteCommentAsync(Guid eventId, Guid commentId, string userId,
        bool isLeader, CancellationToken ct)
    {
        var c = await _db.EventComments.FirstOrDefaultAsync(
            x => x.Id == commentId && x.EventId == eventId, ct).ConfigureAwait(false);
        if (c is null)
            return (false, "Not found.");
        if (c.AuthorUserId != userId && !isLeader)
            return (false, "Forbidden.");
        _db.EventComments.Remove(c);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<EventAlbumEntity> EnsureAlbumAsync(Guid eventId, CancellationToken ct)
    {
        var album = await _db.EventAlbums.FirstOrDefaultAsync(a => a.EventId == eventId, ct).ConfigureAwait(false);
        if (album is not null)
            return album;
        album = new EventAlbumEntity { Id = Guid.NewGuid(), EventId = eventId };
        _db.EventAlbums.Add(album);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return album;
    }

    public async Task<AlbumDetailDto?> GetAlbumForEventAsync(Guid eventId, Func<string, Task<string>> presign,
        CancellationToken ct)
    {
        var ev = await _db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == eventId, ct).ConfigureAwait(false);
        if (ev is null || ev.Status != EventStatus.Published)
            return null;

        var album = await _db.EventAlbums.AsNoTracking()
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.EventId == eventId, ct).ConfigureAwait(false);
        if (album is null)
            return new AlbumDetailDto(Guid.Empty, eventId, ev.Title, Array.Empty<AlbumPhotoDto>());

        var photos = new List<AlbumPhotoDto>();
        foreach (var p in album.Photos.OrderByDescending(x => x.UploadedAtUtc))
        {
            var u = await _db.Users.AsNoTracking().FirstAsync(x => x.Id == p.UploadedByUserId, ct).ConfigureAwait(false);
            var url = await presign(p.ObjectKey).ConfigureAwait(false);
            photos.Add(new AlbumPhotoDto(p.Id, url, $"{u.LastName} {u.FirstName}", p.UploadedAtUtc));
        }

        return new AlbumDetailDto(album.Id, eventId, ev.Title, photos);
    }

    public async Task<(bool ok, string? error)> AddPhotoAsync(Guid eventId, string userId,
        Stream stream, string contentType, string fileName, PortalSettings limits, CancellationToken ct)
    {
        var ev = await _db.Events.FirstOrDefaultAsync(e => e.Id == eventId, ct).ConfigureAwait(false);
        if (ev is null)
            return (false, "Event not found.");

        var user = await _users.FindByIdAsync(userId).ConfigureAwait(false);
        if (user is null)
            return (false, "User not found.");

        var canUpload = user.UserType == UserType.Student && await _users.IsInRoleAsync(user, Roles.Volunteer).ConfigureAwait(false)
                        || await _users.IsInRoleAsync(user, Roles.VolunteerLeader).ConfigureAwait(false);
        if (!canUpload)
            return (false, "Forbidden.");

        if (stream.Length > limits.MaxAlbumPhotoBytes)
            return (false, "File too large.");

        var album = await EnsureAlbumAsync(eventId, ct).ConfigureAwait(false);
        var count = await _db.AlbumPhotos.CountAsync(p => p.AlbumId == album.Id, ct).ConfigureAwait(false);
        if (count >= limits.MaxAlbumPhotosPerEvent)
            return (false, "Photo limit reached.");

        var key = $"events/{eventId}/album/{Guid.NewGuid()}-{Sanitize(fileName)}";
        await _storage.PutObjectAsync(key, stream, contentType, ct).ConfigureAwait(false);

        _db.AlbumPhotos.Add(new AlbumPhotoEntity
        {
            Id = Guid.NewGuid(),
            AlbumId = album.Id,
            ObjectKey = key,
            UploadedByUserId = userId,
            UploadedAtUtc = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> DeletePhotoAsync(Guid eventId, Guid photoId, string userId,
        bool isLeader, CancellationToken ct)
    {
        var photo = await _db.AlbumPhotos
            .Include(p => p.Album)
            .FirstOrDefaultAsync(p => p.Id == photoId && p.Album.EventId == eventId, ct).ConfigureAwait(false);
        if (photo is null)
            return (false, "Not found.");
        if (photo.UploadedByUserId != userId && !isLeader)
            return (false, "Forbidden.");

        await _storage.RemoveObjectAsync(photo.ObjectKey, ct).ConfigureAwait(false);
        _db.AlbumPhotos.Remove(photo);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    private static string Sanitize(string name)
    {
        var s = Path.GetFileName(name);
        return string.IsNullOrEmpty(s) ? "photo" : s.Replace("..", "", StringComparison.Ordinal);
    }

    public async Task<IReadOnlyList<PublicAlbumSummaryDto>> ListPublicAlbumsAsync(
        Func<string, Task<string>> presignCover,
        CancellationToken ct)
    {
        var events = await _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published)
            .Select(e => new { e.Id, e.Title })
            .ToListAsync(ct).ConfigureAwait(false);
        var map = events.ToDictionary(x => x.Id, x => x.Title);
        var albums = await _db.EventAlbums.AsNoTracking()
            .Include(a => a.Photos)
            .Where(a => map.ContainsKey(a.EventId))
            .ToListAsync(ct).ConfigureAwait(false);

        var result = new List<PublicAlbumSummaryDto>();
        foreach (var a in albums)
        {
            var first = a.Photos.OrderByDescending(p => p.UploadedAtUtc).FirstOrDefault();
            var cover = first is null ? null : await presignCover(first.ObjectKey).ConfigureAwait(false);
            result.Add(new PublicAlbumSummaryDto(a.Id, a.EventId, map[a.EventId], cover));
        }

        return result.OrderByDescending(x => x.EventId).ToList();
    }

    public async Task<AlbumDetailDto?> GetPublicAlbumByIdAsync(Guid albumId, Func<string, Task<string>> presign,
        CancellationToken ct)
    {
        var album = await _db.EventAlbums.AsNoTracking()
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.Id == albumId, ct).ConfigureAwait(false);
        if (album is null)
            return null;

        var ev = await _db.Events.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == album.EventId && e.Status == EventStatus.Published, ct)
            .ConfigureAwait(false);
        if (ev is null)
            return null;

        var photos = new List<AlbumPhotoDto>();
        foreach (var p in album.Photos.OrderByDescending(x => x.UploadedAtUtc))
        {
            var u = await _db.Users.AsNoTracking().FirstAsync(x => x.Id == p.UploadedByUserId, ct).ConfigureAwait(false);
            var url = await presign(p.ObjectKey).ConfigureAwait(false);
            photos.Add(new AlbumPhotoDto(p.Id, url, $"{u.LastName} {u.FirstName}", p.UploadedAtUtc));
        }

        return new AlbumDetailDto(album.Id, album.EventId, ev.Title, photos);
    }
}
