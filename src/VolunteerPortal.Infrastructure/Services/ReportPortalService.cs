using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Data;
using VolunteerPortal.Infrastructure.Email;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Infrastructure.Services;

public sealed class ReportPortalService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IObjectStorage _storage;
    private readonly IEmailSender _email;

    public ReportPortalService(
        AppDbContext db,
        UserManager<ApplicationUser> users,
        IObjectStorage storage,
        IEmailSender email)
    {
        _db = db;
        _users = users;
        _storage = storage;
        _email = email;
    }

    public async Task<IReadOnlyList<ReportListItemDto>> ListReportsForLeaderAsync(string leaderId,
        CancellationToken ct)
    {
        return await _db.Reports.AsNoTracking()
            .Where(r => r.GeneratedByUserId == leaderId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReportListItemDto(r.Id, r.Title, r.FileName, r.CreatedAtUtc))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ReportListItemDto>> ListReportsForAcademicAsync(string userId,
        CancellationToken ct)
    {
        var ids = await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && n.ReportId != null)
            .Select(n => n.ReportId!.Value)
            .Distinct()
            .ToListAsync(ct).ConfigureAwait(false);

        return await _db.Reports.AsNoTracking()
            .Where(r => ids.Contains(r.Id))
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReportListItemDto(r.Id, r.Title, r.FileName, r.CreatedAtUtc))
            .ToListAsync(ct).ConfigureAwait(false);
    }

    public async Task<(bool ok, string? error, Guid? id)> GenerateReportAsync(string leaderId, string title,
        PortalSettings limits, CancellationToken ct)
    {
        var events = await _db.Events.AsNoTracking()
            .Where(e => e.CreatedByUserId == leaderId && e.Status == EventStatus.Closed)
            .OrderByDescending(e => e.StartAtUtc)
            .Take(200)
            .ToListAsync(ct).ConfigureAwait(false);

        await using var ms = new MemoryStream();
        using (var wb = new XLWorkbook())
        {
            var ws = wb.Worksheets.Add("Мероприятия");
            ws.Cell(1, 1).Value = "Название";
            ws.Cell(1, 2).Value = "Начало (UTC)";
            ws.Cell(1, 3).Value = "Окончание (UTC)";
            ws.Cell(1, 4).Value = "Участников";
            var row = 2;
            foreach (var e in events)
            {
                var cnt = await _db.EventParticipations.CountAsync(
                    p => p.EventId == e.Id && p.CancelledAtUtc == null && p.Attended == true, ct).ConfigureAwait(false);
                ws.Cell(row, 1).Value = e.Title;
                ws.Cell(row, 2).Value = e.StartAtUtc.UtcDateTime;
                ws.Cell(row, 3).Value = e.EndAtUtc.UtcDateTime;
                ws.Cell(row, 4).Value = cnt;
                row++;
            }

            wb.SaveAs(ms);
        }

        if (ms.Length > limits.MaxReportBytes)
            return (false, "Report file too large.", null);

        ms.Position = 0;
        var id = Guid.NewGuid();
        var key = $"reports/{id}.xlsx";
        await _storage.PutObjectAsync(key, ms, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ct)
            .ConfigureAwait(false);

        var report = new ReportEntity
        {
            Id = id,
            Title = string.IsNullOrWhiteSpace(title) ? "Отчёт" : title.Trim(),
            ObjectKey = key,
            FileName = $"report-{id:N}.xlsx",
            GeneratedByUserId = leaderId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        _db.Reports.Add(report);

        var academicUsers = await _users.GetUsersInRoleAsync(Roles.AcademicStaff).ConfigureAwait(false);
        foreach (var u in academicUsers)
        {
            _db.Notifications.Add(new NotificationEntity
            {
                Id = Guid.NewGuid(),
                UserId = u.Id,
                Title = "Новый отчёт",
                Body = $"Доступен отчёт: {report.Title}",
                Read = false,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                ReportId = report.Id
            });

            if (!string.IsNullOrEmpty(u.Email))
            {
                await _email.SendAsync(u.Email, "Новый отчёт волонтёрского портала",
                    $"<p>Сформирован отчёт <b>{System.Net.WebUtility.HtmlEncode(report.Title)}</b>. " +
                    $"Откройте раздел «Отчёты» портала.</p>", ct).ConfigureAwait(false);
            }
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        return (true, null, report.Id);
    }

    public async Task<(Stream? stream, string? fileName, string? error)> DownloadReportAsync(Guid id, string userId,
        bool isLeader, bool isAcademic, CancellationToken ct)
    {
        var report = await _db.Reports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct).ConfigureAwait(false);
        if (report is null)
            return (null, null, "Not found.");

        if (isLeader && report.GeneratedByUserId != userId)
            return (null, null, "Forbidden.");

        if (isAcademic)
        {
            var allowed = await _db.Notifications.AnyAsync(
                n => n.UserId == userId && n.ReportId == id, ct).ConfigureAwait(false);
            if (!allowed)
                return (null, null, "Forbidden.");
        }

        if (!isLeader && !isAcademic)
            return (null, null, "Forbidden.");

        var stream = await _storage.GetObjectAsync(report.ObjectKey, ct).ConfigureAwait(false);
        return (stream, report.FileName, null);
    }
}

public sealed record ReportListItemDto(Guid Id, string Title, string FileName, DateTimeOffset CreatedAtUtc);
