using System.Security.Claims;

namespace VolunteerPortal.Api;

public static class HttpUser
{
    public static string? Id(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);
}
