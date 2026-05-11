namespace VolunteerPortal.Infrastructure.Data;

public sealed class ReportEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string GeneratedByUserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class NotificationEntity
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool Read { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public Guid? ReportId { get; set; }
}
