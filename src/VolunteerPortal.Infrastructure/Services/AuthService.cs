using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Email;
using VolunteerPortal.Infrastructure.Identity;
using VolunteerPortal.Infrastructure.Options;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class AuthService
{
    private static readonly Regex StudentBookRegex = new(@"^\d{5}$", RegexOptions.Compiled);

    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly AppDbContext _db;
    private readonly JwtTokenService _jwt;
    private readonly JwtOptions _jwtOptions;
    private readonly IEmailSender _email;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles,
        AppDbContext db,
        JwtTokenService jwt,
        IOptions<JwtOptions> jwtOptions,
        IEmailSender email,
        ILogger<AuthService> logger)
    {
        _users = users;
        _roles = roles;
        _db = db;
        _jwt = jwt;
        _jwtOptions = jwtOptions.Value;
        _email = email;
        _logger = logger;
    }

    public async Task<(bool ok, string? error, AuthTokensResponse? tokens)> RegisterStudentAsync(
        RegisterStudentRequest req, CancellationToken ct)
    {
        if (!StudentBookRegex.IsMatch(req.StudentBookNumber))
            return (false, "StudentBookNumber must be exactly 5 digits.", null);

        if (await _db.Users.AnyAsync(u => u.StudentBookNumber == req.StudentBookNumber, ct).ConfigureAwait(false))
            return (false, "Student book number is already registered.", null);

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            EmailConfirmed = true,
            UserType = UserType.Student,
            FirstName = req.FirstName,
            LastName = req.LastName,
            Patronymic = req.Patronymic,
            StudentBookNumber = req.StudentBookNumber,
            GroupName = req.GroupName
        };

        var result = await _users.CreateAsync(user, req.Password).ConfigureAwait(false);
        if (!result.Succeeded)
            return (false, string.Join(" ", result.Errors.Select(e => e.Description)), null);

        await _users.AddToRoleAsync(user, Roles.Volunteer).ConfigureAwait(false);
        return await IssueTokensAsync(user, ct).ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error, AuthTokensResponse? tokens)> RegisterEmployeeAsync(
        RegisterEmployeeRequest req, CancellationToken ct)
    {
        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            EmailConfirmed = true,
            UserType = UserType.Employee,
            FirstName = req.FirstName,
            LastName = req.LastName,
            Patronymic = req.Patronymic,
            EmployeePhone = req.Phone,
            EmployeePosition = req.Position
        };

        var result = await _users.CreateAsync(user, req.Password).ConfigureAwait(false);
        if (!result.Succeeded)
            return (false, string.Join(" ", result.Errors.Select(e => e.Description)), null);

        return await IssueTokensAsync(user, ct).ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error, AuthTokensResponse? tokens)> LoginAsync(
        LoginRequest req, CancellationToken ct)
    {
        var user = await _users.FindByEmailAsync(req.Email).ConfigureAwait(false);
        if (user is null || user.IsBlocked)
            return (false, "Invalid credentials.", null);

        if (!await _users.CheckPasswordAsync(user, req.Password).ConfigureAwait(false))
            return (false, "Invalid credentials.", null);

        return await IssueTokensAsync(user, ct).ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error, AuthTokensResponse? tokens)> RefreshAsync(
        RefreshRequest req, CancellationToken ct)
    {
        var hash = JwtTokenService.HashToken(req.RefreshToken);
        var token = await _db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            .ConfigureAwait(false);
        if (token is null || token.RevokedAtUtc is not null || token.ExpiresAtUtc < DateTimeOffset.UtcNow)
            return (false, "Invalid refresh token.", null);

        if (token.User.IsBlocked)
            return (false, "User is blocked.", null);

        token.RevokedAtUtc = DateTimeOffset.UtcNow;
        var newRaw = JwtTokenService.GenerateRefreshTokenRaw();
        var newHash = JwtTokenService.HashToken(newRaw);
        token.ReplacedByTokenHash = newHash;

        var newEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = token.UserId,
            TokenHash = newHash,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };
        _db.RefreshTokens.Add(newEntity);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        var roles = await _users.GetRolesAsync(token.User).ConfigureAwait(false);
        var access = _jwt.CreateAccessToken(token.User, roles);
        var accessExpires = DateTimeOffset.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes);
        return (true, null, new AuthTokensResponse(access, newRaw, accessExpires));
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken ct)
    {
        var hash = JwtTokenService.HashToken(refreshToken);
        var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            .ConfigureAwait(false);
        if (token is null)
            return;
        token.RevokedAtUtc = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private async Task<(bool ok, string? error, AuthTokensResponse? tokens)> IssueTokensAsync(
        ApplicationUser user, CancellationToken ct)
    {
        var roles = await _users.GetRolesAsync(user).ConfigureAwait(false);
        var access = _jwt.CreateAccessToken(user, roles);
        var rawRefresh = JwtTokenService.GenerateRefreshTokenRaw();
        var refreshEntity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = JwtTokenService.HashToken(rawRefresh),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };
        _db.RefreshTokens.Add(refreshEntity);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        var accessExpires = DateTimeOffset.UtcNow.AddMinutes(_jwtOptions.AccessTokenMinutes);
        return (true, null, new AuthTokensResponse(access, rawRefresh, accessExpires));
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest req, string resetBaseUrl, CancellationToken ct)
    {
        var user = await _users.FindByEmailAsync(req.Email).ConfigureAwait(false);
        if (user is null)
        {
            _logger.LogInformation("Forgot password requested for unknown email");
            return;
        }

        var token = await _users.GeneratePasswordResetTokenAsync(user).ConfigureAwait(false);
        var link =
            $"{resetBaseUrl.TrimEnd('/')}/reset-password?email={Uri.EscapeDataString(req.Email)}&token={Uri.EscapeDataString(token)}";
        await _email
            .SendAsync(req.Email, "Сброс пароля",
                $"<p>Для сброса пароля перейдите по ссылке:</p><p><a href=\"{link}\">{link}</a></p>", ct)
            .ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error)> ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        var user = await _users.FindByEmailAsync(req.Email).ConfigureAwait(false);
        if (user is null)
            return (false, "Invalid request.");

        var result = await _users.ResetPasswordAsync(user, req.Token, req.NewPassword).ConfigureAwait(false);
        return result.Succeeded
            ? (true, null)
            : (false, string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
