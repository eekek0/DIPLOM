using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class DonationPortalService
{
    private readonly AppDbContext _db;

    public DonationPortalService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<DonationCampaignSummaryDto>> GetPublicCampaignsAsync(CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        return await _db.DonationCampaigns.AsNoTracking()
            .Where(c => c.Status == DonationCampaignStatus.Active && c.StartUtc <= now && c.EndUtc >= now)
            .OrderByDescending(c => c.StartUtc)
            .Select(c => new DonationCampaignSummaryDto(c.Id, c.Title, c.CampaignType, c.StartUtc, c.EndUtc))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<DonationCampaignDetailDto?> GetPublicCampaignAsync(Guid id, CancellationToken ct)
    {
        var c = await _db.DonationCampaigns.AsNoTracking()
            .Include(x => x.Needs)
            .FirstOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);
        if (c is null)
            return null;

        return new DonationCampaignDetailDto(
            c.Id,
            c.Title,
            c.Description,
            c.CampaignType,
            c.Status,
            c.StartUtc,
            c.EndUtc,
            c.MoneyExternalInfo,
            c.InKindDropOffInfo,
            c.InKindContact,
            c.Needs.OrderBy(n => n.SortOrder).Select(n => new DonationNeedDto(n.Id, n.Description)).ToList());
    }

    public async Task<(bool ok, string? error, Guid? id)> CreateCampaignAsync(string leaderId,
        DonationCampaignUpsertRequest req, CancellationToken ct)
    {
        var c = new DonationCampaignEntity
        {
            Id = Guid.NewGuid(),
            Title = req.Title.Trim(),
            Description = req.Description,
            CampaignType = req.CampaignType,
            Status = DonationCampaignStatus.Active,
            StartUtc = req.StartUtc,
            EndUtc = req.EndUtc,
            MoneyExternalInfo = req.MoneyExternalInfo,
            InKindDropOffInfo = req.InKindDropOffInfo,
            InKindContact = req.InKindContact,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = leaderId
        };
        _db.DonationCampaigns.Add(c);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null, c.Id);
    }

    public async Task<(bool ok, string? error)> UpdateCampaignAsync(Guid id, string leaderId,
        DonationCampaignUpsertRequest req, CancellationToken ct)
    {
        var c = await _db.DonationCampaigns.FirstOrDefaultAsync(
            x => x.Id == id && x.CreatedByUserId == leaderId, ct).ConfigureAwait(false);
        if (c is null)
            return (false, "Not found.");
        if (c.Status == DonationCampaignStatus.Closed)
            return (false, "Campaign is closed.");

        c.Title = req.Title.Trim();
        c.Description = req.Description;
        c.CampaignType = req.CampaignType;
        c.StartUtc = req.StartUtc;
        c.EndUtc = req.EndUtc;
        c.MoneyExternalInfo = req.MoneyExternalInfo;
        c.InKindDropOffInfo = req.InKindDropOffInfo;
        c.InKindContact = req.InKindContact;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> CloseCampaignAsync(Guid id, string leaderId, CancellationToken ct)
    {
        var c = await _db.DonationCampaigns.FirstOrDefaultAsync(
            x => x.Id == id && x.CreatedByUserId == leaderId, ct).ConfigureAwait(false);
        if (c is null)
            return (false, "Not found.");
        c.Status = DonationCampaignStatus.Closed;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> ReplaceNeedsAsync(Guid id, string leaderId,
        IReadOnlyList<string> needDescriptions, CancellationToken ct)
    {
        var c = await _db.DonationCampaigns.Include(x => x.Needs)
            .FirstOrDefaultAsync(x => x.Id == id && x.CreatedByUserId == leaderId, ct).ConfigureAwait(false);
        if (c is null)
            return (false, "Not found.");
        _db.DonationNeeds.RemoveRange(c.Needs);
        c.Needs.Clear();
        var order = 0;
        foreach (var d in needDescriptions)
        {
            if (string.IsNullOrWhiteSpace(d))
                continue;
            c.Needs.Add(new DonationNeedEntity
            {
                Id = Guid.NewGuid(),
                Description = d.Trim(),
                SortOrder = order++
            });
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<(bool ok, string? error)> AddPledgeAsync(Guid campaignId, string userId,
        InKindPledgeRequest req, CancellationToken ct)
    {
        var c = await _db.DonationCampaigns.FirstOrDefaultAsync(x => x.Id == campaignId, ct).ConfigureAwait(false);
        if (c is null)
            return (false, "Campaign not found.");
        if (c.Status != DonationCampaignStatus.Active)
            return (false, "Campaign is not active.");

        _db.InKindPledges.Add(new InKindPledgeEntity
        {
            Id = Guid.NewGuid(),
            CampaignId = campaignId,
            UserId = userId,
            Message = req.Message,
            PlannedBringAtUtc = req.PlannedBringAtUtc,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null);
    }

    public async Task<IReadOnlyList<InKindPledgeDto>> GetPledgesForLeaderAsync(Guid campaignId, string leaderId,
        CancellationToken ct)
    {
        var ok = await _db.DonationCampaigns.AnyAsync(c => c.Id == campaignId && c.CreatedByUserId == leaderId, ct)
            .ConfigureAwait(false);
        if (!ok)
            return Array.Empty<InKindPledgeDto>();

        var list = await _db.InKindPledges.AsNoTracking()
            .Where(p => p.CampaignId == campaignId)
            .Join(_db.Users.AsNoTracking(), p => p.UserId, u => u.Id,
                (p, u) => new InKindPledgeDto(p.Id, $"{u.LastName} {u.FirstName}", p.Message, p.PlannedBringAtUtc,
                    p.CreatedAtUtc))
            .ToListAsync(ct).ConfigureAwait(false);
        return list.OrderByDescending(x => x.CreatedAtUtc).ToList();
    }
}

public sealed record DonationCampaignSummaryDto(Guid Id, string Title, DonationCampaignType Type,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc);

public sealed record DonationNeedDto(Guid Id, string Description);

public sealed record DonationCampaignDetailDto(
    Guid Id,
    string Title,
    string? Description,
    DonationCampaignType CampaignType,
    DonationCampaignStatus Status,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string? MoneyExternalInfo,
    string? InKindDropOffInfo,
    string? InKindContact,
    IReadOnlyList<DonationNeedDto> Needs);

public sealed record DonationCampaignUpsertRequest(
    string Title,
    string? Description,
    DonationCampaignType CampaignType,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string? MoneyExternalInfo,
    string? InKindDropOffInfo,
    string? InKindContact);

public sealed record InKindPledgeRequest(string? Message, DateTimeOffset? PlannedBringAtUtc);

public sealed record InKindPledgeDto(Guid Id, string UserName, string? Message, DateTimeOffset? PlannedBringAtUtc,
    DateTimeOffset CreatedAtUtc);
