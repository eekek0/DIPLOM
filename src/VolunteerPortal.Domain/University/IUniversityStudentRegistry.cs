namespace VolunteerPortal.Domain.University;

public interface IUniversityStudentRegistry
{
    Task<UniversityStudentRecord?> GetByStudentBookNumberAsync(string studentBookNumber, CancellationToken cancellationToken = default);
}

public sealed record UniversityStudentRecord(
    string StudentBookNumber,
    string FullName,
    string? GroupName,
    bool IsEnrolled);
