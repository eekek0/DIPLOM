using VolunteerPortal.Domain;

namespace VolunteerPortal.Infrastructure.Data;

public sealed class EventEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Place { get; set; }
    public DateTimeOffset StartAtUtc { get; set; }
    public DateTimeOffset EndAtUtc { get; set; }
    public EventStatus Status { get; set; }
    public bool NoRewards { get; set; }
    public int? ExpectedVolunteersInfo { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;

    public ICollection<EventRewardEntity> Rewards { get; set; } = new List<EventRewardEntity>();
    public ICollection<EventRequirementEntity> Requirements { get; set; } = new List<EventRequirementEntity>();
    public ICollection<EventParticipationEntity> Participations { get; set; } = new List<EventParticipationEntity>();
    public ICollection<EventCommentEntity> Comments { get; set; } = new List<EventCommentEntity>();
    public EventAlbumEntity? Album { get; set; }
}

public sealed class EventRewardEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public EventEntity Event { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class EventRequirementEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public EventEntity Event { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public int SortOrder { get; set; }
}

public sealed class EventParticipationEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public EventEntity Event { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public DateTimeOffset JoinedAtUtc { get; set; }
    public DateTimeOffset? CancelledAtUtc { get; set; }
    public string? CancelReason { get; set; }
    public bool? Attended { get; set; }

    public ICollection<ParticipationRequirementEntity> ConfirmedRequirements { get; set; } =
        new List<ParticipationRequirementEntity>();
}

public sealed class ParticipationRequirementEntity
{
    public Guid EventParticipationId { get; set; }
    public EventParticipationEntity Participation { get; set; } = null!;
    public Guid EventRequirementId { get; set; }
    public EventRequirementEntity Requirement { get; set; } = null!;
}

public sealed class EventCommentEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public EventEntity Event { get; set; } = null!;
    public string AuthorUserId { get; set; } = string.Empty;
    public ApplicationUser Author { get; set; } = null!;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class EventAlbumEntity
{
    public Guid Id { get; set; }
    public Guid EventId { get; set; }
    public EventEntity Event { get; set; } = null!;
    public ICollection<AlbumPhotoEntity> Photos { get; set; } = new List<AlbumPhotoEntity>();
}

public sealed class AlbumPhotoEntity
{
    public Guid Id { get; set; }
    public Guid AlbumId { get; set; }
    public EventAlbumEntity Album { get; set; } = null!;
    public string ObjectKey { get; set; } = string.Empty;
    public string UploadedByUserId { get; set; } = string.Empty;
    public ApplicationUser UploadedBy { get; set; } = null!;
    public DateTimeOffset UploadedAtUtc { get; set; }
    public Guid? BatchId { get; set; }
}
