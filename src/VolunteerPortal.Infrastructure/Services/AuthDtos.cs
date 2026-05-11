namespace VolunteerPortal.Infrastructure.Services;

public sealed record AuthTokensResponse(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAtUtc);

public sealed record RegisterStudentRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? Patronymic,
    string StudentBookNumber,
    string? GroupName);

public sealed record RegisterEmployeeRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? Patronymic,
    string? Phone,
    string? Position);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
