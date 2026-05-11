namespace VolunteerPortal.Application.Business;

public static class EventParticipationRules
{
    public static bool CanSelfCancel(DateTimeOffset eventStartUtc, DateTimeOffset nowUtc) =>
        nowUtc <= eventStartUtc.AddHours(-2);
}
