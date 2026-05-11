using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Services;

public sealed record PublicEventSummaryDto(Guid Id, string Title, DateTimeOffset StartAtUtc, DateTimeOffset EndAtUtc, string? Place);

public sealed record RewardDto(Guid Id, string Text);
public sealed record RequirementDto(Guid Id, string Text);

public sealed record PublicEventDetailDto(
    Guid Id,
    string Title,
    string? Description,
    string? Place,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    bool NoRewards,
    int? ExpectedVolunteersInfo,
    IReadOnlyList<RewardDto> Rewards,
    IReadOnlyList<RequirementDto> Requirements,
    int ParticipantCount);

public sealed record EventLeaderDto(
    Guid Id,
    string Title,
    EventStatus Status,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc);

public sealed record EventUpsertRequest(
    string Title,
    string? Description,
    string? Place,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    bool NoRewards,
    int? ExpectedVolunteersInfo,
    IReadOnlyList<string> RewardLines,
    IReadOnlyList<string> RequirementLines);

public sealed record ParticipantDto(string UserId, string FirstName, string LastName, string? GroupName, bool? Attended);

public sealed record CommentDto(Guid Id, string AuthorName, string Body, DateTimeOffset CreatedAtUtc);

public sealed record AlbumPhotoDto(Guid Id, string Url, string UploadedByName, DateTimeOffset UploadedAtUtc);

public sealed record AlbumDetailDto(Guid Id, Guid EventId, string EventTitle, IReadOnlyList<AlbumPhotoDto> Photos);

public sealed record PublicAlbumSummaryDto(Guid AlbumId, Guid EventId, string EventTitle, string? CoverUrl);

public sealed record DirectoryUserMemberDto(
    string UserId,
    string FirstName,
    string LastName,
    string? GroupName,
    string? PhotoUrl,
    string? About,
    string? Skills);

public sealed record DirectoryStaffDto(
    string UserId,
    string FirstName,
    string LastName,
    string? Position,
    string Email,
    string? Phone,
    string? PhotoUrl);
