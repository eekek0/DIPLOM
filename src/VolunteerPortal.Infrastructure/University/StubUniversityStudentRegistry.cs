using VolunteerPortal.Domain.University;

namespace VolunteerPortal.Infrastructure.University;

public sealed class StubUniversityStudentRegistry : IUniversityStudentRegistry
{
    public Task<UniversityStudentRecord?> GetByStudentBookNumberAsync(
        string studentBookNumber,
        CancellationToken cancellationToken = default)
    {
        UniversityStudentRecord? record = studentBookNumber switch
        {
            "00000" => null,
            _ => new UniversityStudentRecord(
                studentBookNumber,
                FullName: "Заглушка: студент " + studentBookNumber,
                GroupName: "ИИ-21",
                IsEnrolled: true)
        };
        return Task.FromResult(record);
    }
}
