using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class AdminPortalService
{
    private static readonly string[] AssignableRoles =
    {
        Roles.VolunteerLeader,
        Roles.AcademicStaff,
        Roles.Administrator
    };

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public AdminPortalService(AppDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<IReadOnlyList<AdminUserListItemDto>> ListUsersAsync(CancellationToken ct)
    {
        var ids = await _db.Users.AsNoTracking().OrderBy(u => u.LastName).Select(u => u.Id).ToListAsync(ct)
            .ConfigureAwait(false);
        var list = new List<AdminUserListItemDto>();
        foreach (var id in ids)
        {
            var u = await _users.FindByIdAsync(id).ConfigureAwait(false);
            if (u is null)
                continue;
            var roles = await _users.GetRolesAsync(u).ConfigureAwait(false);
            list.Add(new AdminUserListItemDto(
                u.Id,
                u.Email ?? string.Empty,
                u.FirstName,
                u.LastName,
                u.UserType,
                u.IsBlocked,
                roles.ToArray()));
        }

        return list;
    }

    public async Task<AdminUserDetailDto?> GetUserAsync(string id, CancellationToken ct)
    {
        var u = await _users.FindByIdAsync(id).ConfigureAwait(false);
        if (u is null)
            return null;
        var roles = await _users.GetRolesAsync(u).ConfigureAwait(false);
        return new AdminUserDetailDto(
            u.Id,
            u.Email ?? string.Empty,
            u.FirstName,
            u.LastName,
            u.UserType,
            u.IsBlocked,
            roles.ToArray());
    }

    public async Task<(bool ok, string? error)> UpdateRolesAsync(string actorId, string targetUserId,
        IReadOnlyList<string> roles, CancellationToken ct)
    {
        if (actorId == targetUserId && !roles.Contains(Roles.Administrator))
            return (false, "Cannot remove own administrator role.");

        var target = await _users.FindByIdAsync(targetUserId).ConfigureAwait(false);
        if (target is null)
            return (false, "User not found.");

        var incoming = roles.Where(r => AssignableRoles.Contains(r)).Distinct().ToArray();
        var current = (await _users.GetRolesAsync(target).ConfigureAwait(false)).ToHashSet();

        foreach (var r in AssignableRoles)
        {
            var shouldHave = incoming.Contains(r);
            var has = current.Contains(r);
            if (shouldHave && !has)
                await _users.AddToRoleAsync(target, r).ConfigureAwait(false);
            if (!shouldHave && has)
                await _users.RemoveFromRoleAsync(target, r).ConfigureAwait(false);
        }

        await WriteAuditAsync(actorId, "RolesUpdated", $"User {targetUserId}: {string.Join(',', incoming)}", ct)
            .ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> SetBlockedAsync(string actorId, string targetUserId, bool blocked,
        CancellationToken ct)
    {
        if (actorId == targetUserId)
            return (false, "Cannot block yourself.");

        var target = await _users.FindByIdAsync(targetUserId).ConfigureAwait(false);
        if (target is null)
            return (false, "User not found.");

        target.IsBlocked = blocked;
        await _users.UpdateAsync(target).ConfigureAwait(false);
        await WriteAuditAsync(actorId, blocked ? "UserBlocked" : "UserUnblocked", targetUserId, ct)
            .ConfigureAwait(false);
        return (true, null);
    }

    public async Task<IReadOnlyList<AuditLogEntryDto>> ListAuditAsync(CancellationToken ct)
    {
        return await _db.AuditLogEntries.AsNoTracking()
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(500)
            .Select(a => new AuditLogEntryDto(a.Id, a.CreatedAtUtc, a.ActorUserId, a.Action, a.Details))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<PortalSettingsDto> GetSettingsAsync(CancellationToken ct)
    {
        var s = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, ct)
            .ConfigureAwait(false);
        return new PortalSettingsDto(s.MaxAlbumPhotoBytes, s.MaxAlbumPhotosPerEvent, s.MaxNewsCoverBytes,
            s.MaxReportBytes);
    }

    public async Task UpdateSettingsAsync(string actorId, PortalSettingsDto dto, CancellationToken ct)
    {
        var s = await _db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, ct)
            .ConfigureAwait(false);
        s.MaxAlbumPhotoBytes = dto.MaxAlbumPhotoBytes;
        s.MaxAlbumPhotosPerEvent = dto.MaxAlbumPhotosPerEvent;
        s.MaxNewsCoverBytes = dto.MaxNewsCoverBytes;
        s.MaxReportBytes = dto.MaxReportBytes;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        await WriteAuditAsync(actorId, "SettingsUpdated", null, ct).ConfigureAwait(false);
    }

    private async Task WriteAuditAsync(string actorId, string action, string? details, CancellationToken ct)
    {
        _db.AuditLogEntries.Add(new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ActorUserId = actorId,
            Action = action,
            Details = details
        });
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}

public sealed record AdminUserListItemDto(
    string Id,
    string Email,
    string FirstName,
    string LastName,
    UserType UserType,
    bool IsBlocked,
    IReadOnlyList<string> Roles);

public sealed record AdminUserDetailDto(
    string Id,
    string Email,
    string FirstName,
    string LastName,
    UserType UserType,
    bool IsBlocked,
    IReadOnlyList<string> Roles);

public sealed record AuditLogEntryDto(Guid Id, DateTimeOffset CreatedAtUtc, string ActorUserId, string Action,
    string? Details);

public sealed record PortalSettingsDto(long MaxAlbumPhotoBytes, int MaxAlbumPhotosPerEvent, long MaxNewsCoverBytes,
    long MaxReportBytes);
