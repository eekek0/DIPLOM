namespace VolunteerPortal.Infrastructure.Data;

/// <summary>Singleton row (Id = 00000000-0000-0000-0000-000000000001).</summary>
public sealed class PortalSettings
{
    public Guid Id { get; set; }
    public long MaxAlbumPhotoBytes { get; set; } = 10 * 1024 * 1024;
    public int MaxAlbumPhotosPerEvent { get; set; } = 200;
    public long MaxNewsCoverBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxReportBytes { get; set; } = 20 * 1024 * 1024;
}
