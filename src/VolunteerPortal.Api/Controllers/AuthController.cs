using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Services;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly IConfiguration _config;

    public AuthController(AuthService auth, IConfiguration config)
    {
        _auth = auth;
        _config = config;
    }

    [HttpPost("register/student")]
    public async Task<IActionResult> RegisterStudent([FromBody] RegisterStudentRequest req,
        CancellationToken cancellationToken)
    {
        var (ok, err, tokens) = await _auth.RegisterStudentAsync(req, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(tokens) : BadRequest(new { error = err });
    }

    [HttpPost("register/employee")]
    public async Task<IActionResult> RegisterEmployee([FromBody] RegisterEmployeeRequest req,
        CancellationToken cancellationToken)
    {
        var (ok, err, tokens) = await _auth.RegisterEmployeeAsync(req, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(tokens) : BadRequest(new { error = err });
    }

    [HttpGet("demo-quick-login")]
    public IActionResult DemoQuickLogin()
    {
        if (!_config.GetValue("SeedDemo:Enabled", false))
            return Ok(new { enabled = false });

        var password = _config["SeedDemo:Password"];
        if (string.IsNullOrWhiteSpace(password))
            password = "Demo123!";

        var accounts = DemoQuickLoginCatalog.BuildAccounts()
            .Select(a => new { email = a.Email, displayName = a.DisplayName, roleHint = a.RoleHint })
            .ToList();

        return Ok(new { enabled = true, password, accounts });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req, CancellationToken cancellationToken)
    {
        var (ok, err, tokens) = await _auth.LoginAsync(req, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(tokens) : Unauthorized(new { error = err });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest req, CancellationToken cancellationToken)
    {
        var (ok, err, tokens) = await _auth.RefreshAsync(req, cancellationToken).ConfigureAwait(false);
        return ok ? Ok(tokens) : Unauthorized(new { error = err });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest req, CancellationToken cancellationToken)
    {
        await _auth.LogoutAsync(req.RefreshToken, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> Forgot([FromBody] ForgotPasswordRequest req,
        CancellationToken cancellationToken)
    {
        var baseUrl = _config["App:PublicBaseUrl"] ?? "http://localhost:5173";
        await _auth.ForgotPasswordAsync(req, baseUrl, cancellationToken).ConfigureAwait(false);
        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> Reset([FromBody] ResetPasswordRequest req, CancellationToken cancellationToken)
    {
        var (ok, err) = await _auth.ResetPasswordAsync(req, cancellationToken).ConfigureAwait(false);
        return ok ? NoContent() : BadRequest(new { error = err });
    }
}
