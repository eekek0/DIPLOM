using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Data;

public sealed class DonationCampaignEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DonationCampaignType CampaignType { get; set; }
    public DonationCampaignStatus Status { get; set; }
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public string? MoneyExternalInfo { get; set; }
    public string? InKindDropOffInfo { get; set; }
    public string? InKindContact { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public ICollection<DonationNeedEntity> Needs { get; set; } = new List<DonationNeedEntity>();
    public ICollection<InKindPledgeEntity> Pledges { get; set; } = new List<InKindPledgeEntity>();
}

public sealed class DonationNeedEntity
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public DonationCampaignEntity Campaign { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class InKindPledgeEntity
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public DonationCampaignEntity Campaign { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string? Message { get; set; }
    public DateTimeOffset? PlannedBringAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
