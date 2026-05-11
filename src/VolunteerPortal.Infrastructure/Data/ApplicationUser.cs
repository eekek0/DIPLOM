using Microsoft.AspNetCore.Identity;
using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Data;

public sealed class ApplicationUser : IdentityUser
{
    public UserType UserType { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Patronymic { get; set; }
    public string? StudentBookNumber { get; set; }
    public string? GroupName { get; set; }
    public string? EmployeePosition { get; set; }
    public string? EmployeePhone { get; set; }
    public string? AvatarObjectKey { get; set; }
    public bool IsBlocked { get; set; }
    public string? VolunteerAbout { get; set; }
    public string? VolunteerSkills { get; set; }
    public VolunteerActivityState VolunteerActivityState { get; set; } = VolunteerActivityState.Active;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
