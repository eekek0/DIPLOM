namespace VolunteerPortal.Domain;

public static class Roles
{
    public const string Volunteer = nameof(Volunteer);
    public const string VolunteerLeader = nameof(VolunteerLeader);
    public const string AcademicStaff = nameof(AcademicStaff);
    public const string Administrator = nameof(Administrator);

    public static readonly IReadOnlyList<string> All =
    [
        Volunteer,
        VolunteerLeader,
        AcademicStaff,
        Administrator
    ];
}
