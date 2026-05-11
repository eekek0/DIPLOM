using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class DirectoryService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public DirectoryService(AppDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    public async Task<DirectoryResponse> GetDirectoryAsync(ClaimsPrincipal? principal, Func<string?, Task<string?>> presignAvatar,
        CancellationToken ct)
    {
        var callerId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        ApplicationUser? caller = null;
        if (!string.IsNullOrEmpty(callerId))
            caller = await _users.FindByIdAsync(callerId).ConfigureAwait(false);

        var showAbout = caller is not null;
        var showStaffContacts = caller is not null &&
                                (await IsInAnyRoleAsync(caller, new[] { Roles.VolunteerLeader, Roles.AcademicStaff }, ct)
                                    .ConfigureAwait(false));

        var studentsQuery = _db.Users.AsNoTracking()
            .Where(u => u.UserType == UserType.Student && u.StudentBookNumber != null && !u.IsBlocked);
        if (!showAbout)
            studentsQuery = studentsQuery.Where(u => u.VolunteerActivityState == VolunteerActivityState.Active);

        var students = await studentsQuery
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .ToListAsync(ct).ConfigureAwait(false);

        var studentDtos = new List<DirectoryUserMemberDto>();
        foreach (var u in students)
        {
            var photo = await presignAvatar(u.AvatarObjectKey).ConfigureAwait(false);
            studentDtos.Add(new DirectoryUserMemberDto(
                u.Id,
                u.FirstName,
                u.LastName,
                u.GroupName,
                photo,
                showAbout ? u.VolunteerAbout : null,
                showAbout ? u.VolunteerSkills : null));
        }

        List<DirectoryStaffDto>? staff = null;
        if (showStaffContacts)
        {
            var staffUsers = await _db.Users.AsNoTracking()
                .Where(u => u.UserType == UserType.Employee && !u.IsBlocked)
                .ToListAsync(ct).ConfigureAwait(false);

            var filtered = new List<ApplicationUser>();
            foreach (var u in staffUsers)
            {
                if (await _users.IsInRoleAsync(u, Roles.VolunteerLeader).ConfigureAwait(false) ||
                    await _users.IsInRoleAsync(u, Roles.AcademicStaff).ConfigureAwait(false))
                    filtered.Add(u);
            }

            staff = new List<DirectoryStaffDto>();
            foreach (var u in filtered.OrderBy(x => x.LastName))
            {
                var photo = await presignAvatar(u.AvatarObjectKey).ConfigureAwait(false);
                staff.Add(new DirectoryStaffDto(
                    u.Id,
                    u.FirstName,
                    u.LastName,
                    u.EmployeePosition,
                    u.Email ?? string.Empty,
                    u.EmployeePhone,
                    photo));
            }
        }

        return new DirectoryResponse(studentDtos, staff);
    }

    private async Task<bool> IsInAnyRoleAsync(ApplicationUser user, string[] roles, CancellationToken ct)
    {
        foreach (var r in roles)
        {
            if (await _users.IsInRoleAsync(user, r).ConfigureAwait(false))
                return true;
        }

        return false;
    }
}

public sealed record DirectoryResponse(IReadOnlyList<DirectoryUserMemberDto> Students,
    IReadOnlyList<DirectoryStaffDto>? Staff);
