using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VolunteerPortal.Domain.University;

namespace VolunteerPortal.Api.Controllers;

[ApiController]
[Route("api/v1/university")]
[Authorize]
public sealed class UniversityController : ControllerBase
{
    private readonly IUniversityStudentRegistry _registry;

    public UniversityController(IUniversityStudentRegistry registry) => _registry = registry;

    [HttpGet("student-record")]
    public async Task<IActionResult> StudentRecord([FromQuery] string studentBookNumber,
        CancellationToken cancellationToken)
    {
        var r = await _registry.GetByStudentBookNumberAsync(studentBookNumber, cancellationToken)
            .ConfigureAwait(false);
        return r is null ? NotFound() : Ok(r);
    }
}
