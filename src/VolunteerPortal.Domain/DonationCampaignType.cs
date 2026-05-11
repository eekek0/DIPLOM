namespace VolunteerPortal.Domain;

[Flags]
public enum DonationCampaignType
{
    None = 0,
    Money = 1,
    InKind = 2,
    Both = Money | InKind
}
