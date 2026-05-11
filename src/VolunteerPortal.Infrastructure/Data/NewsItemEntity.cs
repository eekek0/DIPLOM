using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Data;

public sealed class NewsItemEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string ArticleUrl { get; set; } = string.Empty;
    public NewsStatus Status { get; set; }
    public string? CoverObjectKey { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
}
