using System.Net.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VolunteerPortal.Domain;
using VolunteerPortal.Infrastructure.Options;
using VolunteerPortal.Infrastructure.Services;
using VolunteerPortal.Infrastructure.Storage;

namespace VolunteerPortal.Infrastructure.Data;

/// <summary>Идемпотентное заполнение БД демо-данными (префикс заголовков «[ДЕМО]»).</summary>
public static class DemoDataSeeder
{
    public const string MarkerPrefix = "[ДЕМО]";

    private static readonly byte[] TinyPng =
        Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    private static readonly string[] PublishedTitles =
    {
        "Субботник", "Эко-субботник", "Визит в приют", "Сбор макулатуры", "Кормление птиц", "Суббота добрых дел",
        "Уборка сквера", "Посадка цветов", "Раздача листовок", "Мастер-класс для детей", "Спортивный день",
        "Квест по кампусу", "Благотворительная ярмарка", "Сбор пластика", "Помощь библиотеке"
    };

    private static readonly string[] Places =
    {
        "Главный корпус", "Спорткомплекс", "Общежитие №1", "Общежитие №2", "Актовый зал", "Парк у озера",
        "Студенческий клуб", "Аудитория 201", "Аудитория 305", "Спортзал", "Коворкинг", "Столовая", "Медпункт",
        "Конференц-зал", "Онлайн (Zoom)"
    };

    private static readonly string[] NewsSummaries =
    {
        "Итоги и фотоотчёт.", "Благодарим всех участников.", "Регистрация открыта.", "Краткая сводка за неделю.",
        "Приглашаем волонтёров.", "Объявляем даты.", "Напоминание о правилах.", "Интервью с организаторами."
    };

    public static async Task SeedIfEnabledAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var config = sp.GetRequiredService<IConfiguration>();
        if (!config.GetValue("SeedDemo:Enabled", false))
            return;

        var db = sp.GetRequiredService<AppDbContext>();
        if (await db.Events.AsNoTracking().AnyAsync(e => e.Title.StartsWith(MarkerPrefix), cancellationToken)
                .ConfigureAwait(false))
            return;

        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DemoDataSeeder));
        var seedOpts = sp.GetRequiredService<IOptions<SeedDemoOptions>>().Value;
        var password = seedOpts.Password;
        if (string.IsNullOrWhiteSpace(password))
            password = "Demo123!";

        var settings = await db.PortalSettings.AsNoTracking()
            .FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken).ConfigureAwait(false);
        var imageBudget = Math.Clamp(seedOpts.MaxAlbumImagesTotal, 0, 2000);

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var leader = await EnsureUserAsync(users, "demo.leader@volunteer.local", password, u =>
        {
            u.UserType = UserType.Employee;
            u.FirstName = "Иван";
            u.LastName = "Руководов";
            u.EmployeePosition = "Руководитель волонтёрского направления";
            u.EmployeePhone = "+375291111111";
        }, Roles.VolunteerLeader, cancellationToken).ConfigureAwait(false);

        var academic = await EnsureUserAsync(users, "demo.academic@volunteer.local", password, u =>
        {
            u.UserType = UserType.Employee;
            u.FirstName = "Мария";
            u.LastName = "Деканова";
            u.EmployeePosition = "Деканат";
            u.EmployeePhone = "+375292222222";
        }, Roles.AcademicStaff, cancellationToken).ConfigureAwait(false);

        var student1 = await EnsureUserAsync(users, "demo.student1@volunteer.local", password, u =>
        {
            u.UserType = UserType.Student;
            u.FirstName = "Алексей";
            u.LastName = "Волонтёров";
            u.StudentBookNumber = "11111";
            u.GroupName = "ИС-21";
            u.VolunteerAbout = "Участвую в мероприятиях кампуса.";
            u.VolunteerSkills = "Организация людей, фотография.";
            u.VolunteerActivityState = VolunteerActivityState.Active;
        }, Roles.Volunteer, cancellationToken).ConfigureAwait(false);

        var student2 = await EnsureUserAsync(users, "demo.student2@volunteer.local", password, u =>
        {
            u.UserType = UserType.Student;
            u.FirstName = "Елена";
            u.LastName = "Участникова";
            u.StudentBookNumber = "22222";
            u.GroupName = "ИС-22";
            u.VolunteerAbout = "Люблю экологические акции.";
            u.VolunteerSkills = "Экология, работа с детьми.";
            u.VolunteerActivityState = VolunteerActivityState.Active;
        }, Roles.Volunteer, cancellationToken).ConfigureAwait(false);

        var studentInactive = await EnsureUserAsync(users, "demo.student.inactive@volunteer.local", password, u =>
        {
            u.UserType = UserType.Student;
            u.FirstName = "Пётр";
            u.LastName = "Неактивный";
            u.StudentBookNumber = "33333";
            u.GroupName = "ПИ-20";
            u.VolunteerActivityState = VolunteerActivityState.TemporarilyInactive;
        }, Roles.Volunteer, cancellationToken).ConfigureAwait(false);

        await EnsureUserAsync(users, "demo.pending@volunteer.local", password, u =>
        {
            u.UserType = UserType.Employee;
            u.FirstName = "Олег";
            u.LastName = "Ожидание";
            u.EmployeePosition = "Специалист";
            u.EmployeePhone = "+375293333333";
        }, null, cancellationToken).ConfigureAwait(false);

        await EnsureUserAsync(users, "demo.blocked@volunteer.local", password, u =>
        {
            u.UserType = UserType.Student;
            u.FirstName = "Заблок";
            u.LastName = "Пользователь";
            u.StudentBookNumber = "44444";
            u.GroupName = "ЮР-19";
            u.IsBlocked = true;
        }, Roles.Volunteer, cancellationToken).ConfigureAwait(false);

        if (leader is null || academic is null || student1 is null || student2 is null || studentInactive is null)
        {
            log.LogWarning("Demo seed skipped: failed to create core users.");
            return;
        }

        var batchStudents = new List<ApplicationUser>();
        var firstNames = new[]
        {
            "Анна", "Борис", "Виктор", "Галина", "Дмитрий", "Екатерина", "Жанна", "Захар", "Ирина", "Константин",
            "Людмила", "Михаил"
        };
        for (var i = 1; i <= DemoQuickLoginCatalog.BatchVolunteerCount; i++)
        {
            var fn = firstNames[i % firstNames.Length];
            var book = (50000 + i).ToString();
            var group = $"ИС-{20 + (i % 6)}";
            var idx = i;
            var u = await EnsureUserAsync(users, $"demo.vol.{i:00}@volunteer.local", password, x =>
            {
                x.UserType = UserType.Student;
                x.FirstName = fn;
                x.LastName = $"Пакет-{idx:00}";
                x.StudentBookNumber = book;
                x.GroupName = group;
                x.VolunteerAbout = "Демо-профиль для нагрузочного просмотра справочника.";
                x.VolunteerSkills = "Коммуникация, организация, работа в команде.";
                x.VolunteerActivityState = VolunteerActivityState.Active;
            }, Roles.Volunteer, cancellationToken).ConfigureAwait(false);
            if (u is not null)
                batchStudents.Add(u);
        }

        var volunteerPool = new List<ApplicationUser> { student1, student2 };
        volunteerPool.AddRange(batchStudents);
        var rng = new Random(42);
        var now = DateTimeOffset.UtcNow;

        var events = new List<EventEntity>();

        var evPublished = NewEvent(
            $"{MarkerPrefix} Субботник на территории кампуса",
            "Уборка территории, посадка деревьев. Демо-данные для проверки требований и участия.",
            "Главный корпус, двор",
            now.AddDays(7),
            now.AddDays(7).AddHours(4),
            EventStatus.Published,
            leader.Id);
        evPublished.NoRewards = false;
        evPublished.ExpectedVolunteersInfo = 25;
        evPublished.Rewards.Add(new EventRewardEntity
            { Id = Guid.NewGuid(), Text = "Сертификат участника", SortOrder = 0 });
        evPublished.Rewards.Add(new EventRewardEntity
            { Id = Guid.NewGuid(), Text = "Обед от организаторов", SortOrder = 1 });
        var req1 = new EventRequirementEntity
            { Id = Guid.NewGuid(), Text = "Готов работать на улице в течение 3 часов", SortOrder = 0 };
        var req2 = new EventRequirementEntity
            { Id = Guid.NewGuid(), Text = "Имею перчатки и обувь для улицы", SortOrder = 1 };
        evPublished.Requirements.Add(req1);
        evPublished.Requirements.Add(req2);
        events.Add(evPublished);

        var evSimple = NewEvent(
            $"{MarkerPrefix} Встреча волонтёров (без чек-листа)",
            "Короткая встреча без дополнительных требований.",
            "Аудитория 301",
            now.AddDays(14),
            now.AddDays(14).AddHours(2),
            EventStatus.Published,
            leader.Id);
        events.Add(evSimple);

        var evDraft = NewEvent(
            $"{MarkerPrefix} Черновик: лекция о волонтёрстве",
            "Событие в статусе черновика.",
            "Онлайн-ссылка будет позже",
            now.AddDays(21),
            now.AddDays(21).AddHours(1),
            EventStatus.Draft,
            leader.Id);
        events.Add(evDraft);

        var evClosed = NewEvent(
            $"{MarkerPrefix} Завершённая акция «Чистый двор»",
            "Уже закрытое мероприятие с учётом присутствия.",
            "Общежитие №2",
            now.AddDays(-14),
            now.AddDays(-14).AddHours(3),
            EventStatus.Closed,
            leader.Id);
        events.Add(evClosed);

        var evCancelled = NewEvent(
            $"{MarkerPrefix} Отменённый концерт",
            "Отменено организатором.",
            "Актовый зал",
            now.AddDays(3),
            now.AddDays(3).AddHours(2),
            EventStatus.Cancelled,
            leader.Id);
        events.Add(evCancelled);

        for (var i = 0; i < 44; i++)
        {
            var start = now.AddDays(-60 + i * 2).AddHours(10 + (i % 5));
            events.Add(NewEvent(
                $"{MarkerPrefix} {PublishedTitles[i % PublishedTitles.Length]} — серия {i + 1}",
                $"Массовое демо-мероприятие #{i + 1}. Статус: опубликовано.",
                Places[i % Places.Length],
                start,
                start.AddHours(2 + (i % 4)),
                EventStatus.Published,
                leader.Id));
        }

        for (var i = 0; i < 30; i++)
        {
            var start = now.AddDays(-120 + i * 3).AddHours(9);
            var e = NewEvent(
                $"{MarkerPrefix} Архив: {PublishedTitles[(i + 3) % PublishedTitles.Length]} ({i + 1})",
                "Закрытое мероприятие для отчётов и галерей.",
                Places[(i + 2) % Places.Length],
                start,
                start.AddHours(3),
                EventStatus.Closed,
                leader.Id);
            e.NoRewards = rng.Next(4) == 0;
            e.ExpectedVolunteersInfo = rng.Next(8, 60);
            events.Add(e);
        }

        for (var i = 0; i < 18; i++)
        {
            var start = now.AddDays(30 + i * 4);
            events.Add(NewEvent(
                $"{MarkerPrefix} Черновик плана — блок {i + 1}",
                "Черновик для проверки кабинета лидера.",
                Places[(i + 5) % Places.Length],
                start,
                start.AddHours(2),
                EventStatus.Draft,
                leader.Id));
        }

        for (var i = 0; i < 10; i++)
        {
            var start = now.AddDays(5 + i);
            events.Add(NewEvent(
                $"{MarkerPrefix} Отмена по погоде — кейс {i + 1}",
                "Отменённые события в ленте.",
                Places[(i + 1) % Places.Length],
                start,
                start.AddHours(2),
                EventStatus.Cancelled,
                leader.Id));
        }

        db.Events.AddRange(events);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var part1 = NewParticipation(evPublished.Id, student1.Id, now.AddDays(-1));
        var part2 = NewParticipation(evPublished.Id, student2.Id, now.AddDays(-1));
        db.EventParticipations.AddRange(part1, part2);
        db.ParticipationRequirements.AddRange(
            new ParticipationRequirementEntity
                { EventParticipationId = part1.Id, EventRequirementId = req1.Id },
            new ParticipationRequirementEntity
                { EventParticipationId = part1.Id, EventRequirementId = req2.Id },
            new ParticipationRequirementEntity
                { EventParticipationId = part2.Id, EventRequirementId = req1.Id },
            new ParticipationRequirementEntity
                { EventParticipationId = part2.Id, EventRequirementId = req2.Id });

        db.EventParticipations.Add(NewParticipation(evSimple.Id, student1.Id, now.AddDays(-2)));

        db.EventParticipations.AddRange(
            NewParticipation(evClosed.Id, student1.Id, now.AddDays(-20), true),
            NewParticipation(evClosed.Id, student2.Id, now.AddDays(-20), false),
            NewParticipation(evClosed.Id, studentInactive.Id, now.AddDays(-20), true));

        foreach (var ev in events.Where(e =>
                     e.Status == EventStatus.Published && e.Id != evPublished.Id && e.Id != evSimple.Id))
        {
            var take = rng.Next(6, Math.Min(22, volunteerPool.Count));
            Shuffle(volunteerPool, rng);
            foreach (var u in volunteerPool.Take(take))
                db.EventParticipations.Add(NewParticipation(ev.Id, u.Id, now.AddDays(-rng.Next(1, 40))));
        }

        foreach (var ev in events.Where(e => e.Status == EventStatus.Closed && e.Id != evClosed.Id))
        {
            var take = rng.Next(4, Math.Min(16, volunteerPool.Count));
            Shuffle(volunteerPool, rng);
            foreach (var u in volunteerPool.Take(take))
            {
                var attended = rng.Next(5) != 0;
                db.EventParticipations.Add(NewParticipation(ev.Id, u.Id, ev.StartAtUtc.AddDays(-2), attended));
            }
        }

        var commentBodies = new[]
        {
            "Запишусь!", "Буду с радостью.", "Есть вопрос по времени.", "Могу прийти пораньше.", "Нужна справка?",
            "Готов помочь с фото.", "Возьму с собой друг.", "Подтверждаю участие.", "До встречи на месте!",
            "Есть ли инструменты?", "Могу вести машину.", "Предпочитаю вторую смену."
        };

        foreach (var ev in events.Where(e => e.Status == EventStatus.Published).Take(36))
        {
            var n = rng.Next(3, 9);
            Shuffle(volunteerPool, rng);
            for (var c = 0; c < n; c++)
            {
                var author = volunteerPool[c % volunteerPool.Count];
                db.EventComments.Add(new EventCommentEntity
                {
                    Id = Guid.NewGuid(),
                    EventId = ev.Id,
                    AuthorUserId = author.Id,
                    Body = commentBodies[rng.Next(commentBodies.Length)],
                    CreatedAtUtc = now.AddHours(-rng.Next(1, 200))
                });
            }
        }

        db.EventComments.Add(new EventCommentEntity
        {
            Id = Guid.NewGuid(),
            EventId = evPublished.Id,
            AuthorUserId = student1.Id,
            Body = "Запишусь с радостью! Есть вопрос по инструментам.",
            CreatedAtUtc = now.AddHours(-5)
        });
        db.EventComments.Add(new EventCommentEntity
        {
            Id = Guid.NewGuid(),
            EventId = evPublished.Id,
            AuthorUserId = student2.Id,
            Body = "Буду на месте к 9:00.",
            CreatedAtUtc = now.AddHours(-3)
        });

        for (var n = 0; n < 32; n++)
        {
            var published = n % 5 != 0;
            db.NewsItems.Add(new NewsItemEntity
            {
                Id = Guid.NewGuid(),
                Title = $"{MarkerPrefix} Новость кампуса — выпуск {n + 1}",
                Summary = NewsSummaries[n % NewsSummaries.Length],
                ArticleUrl = $"https://example.org/news/demo-{n + 1}",
                Status = published ? NewsStatus.Published : NewsStatus.Draft,
                PublishedAtUtc = published ? now.AddDays(-n / 2) : null,
                CreatedAtUtc = now.AddDays(-n),
                CreatedByUserId = leader.Id
            });
        }

        for (var c = 0; c < 14; c++)
        {
            var type = (DonationCampaignType)(1 + (c % 3));
            var active = c % 6 != 0;
            var start = now.AddDays(-20 + c * 2);
            var camp = new DonationCampaignEntity
            {
                Id = Guid.NewGuid(),
                Title = $"{MarkerPrefix} Кампания помощи №{c + 1}",
                Description = "Демо-кампания: проверка списков потребностей и обязательств.",
                CampaignType = type,
                Status = active ? DonationCampaignStatus.Active : DonationCampaignStatus.Closed,
                StartUtc = start,
                EndUtc = start.AddDays(45),
                MoneyExternalInfo = type.HasFlag(DonationCampaignType.Money) ? "Реквизиты: BY00 DEMO00000000000000" : null,
                InKindDropOffInfo = type.HasFlag(DonationCampaignType.InKind) ? $"Кабинет {100 + (c % 40)}, корпус Б" : null,
                InKindContact = "demo.leader@volunteer.local",
                CreatedAtUtc = now,
                CreatedByUserId = leader.Id
            };
            for (var k = 0; k < 2 + (c % 4); k++)
            {
                camp.Needs.Add(new DonationNeedEntity
                {
                    Id = Guid.NewGuid(),
                    Description = $"Потребность {k + 1} для кампании {c + 1}",
                    SortOrder = k
                });
            }

            db.DonationCampaigns.Add(camp);

            Shuffle(volunteerPool, rng);
            foreach (var u in volunteerPool.Take(3 + (c % 5)))
            {
                db.InKindPledges.Add(new InKindPledgeEntity
                {
                    Id = Guid.NewGuid(),
                    CampaignId = camp.Id,
                    UserId = u.Id,
                    Message = $"Помогу с пунктом {(c % 3) + 1}.",
                    PlannedBringAtUtc = now.AddDays(7 + (c % 10)),
                    CreatedAtUtc = now.AddHours(-rng.Next(1, 100))
                });
            }
        }

        db.AuditLogEntries.Add(new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            CreatedAtUtc = now,
            ActorUserId = leader.Id,
            Action = "DemoDataSeeded",
            Details = "Автоматическое заполнение демо-данных (расширенный набор)."
        });
        for (var a = 0; a < 24; a++)
        {
            db.AuditLogEntries.Add(new AuditLogEntry
            {
                Id = Guid.NewGuid(),
                CreatedAtUtc = now.AddMinutes(-a),
                ActorUserId = leader.Id,
                Action = "DemoAuditNoise",
                Details = $"Служебная запись демо #{a + 1}"
            });
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var albumTargets = events
            .Where(e => e.Status is EventStatus.Published or EventStatus.Closed)
            .OrderByDescending(e => e.StartAtUtc)
            .Take(52)
            .ToList();

        var albums = new List<EventAlbumEntity>();
        foreach (var ev in albumTargets)
        {
            var album = new EventAlbumEntity { Id = Guid.NewGuid(), EventId = ev.Id };
            albums.Add(album);
            db.EventAlbums.Add(album);
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var storage = sp.GetRequiredService<IObjectStorage>();
        var httpFactory = sp.GetRequiredService<IHttpClientFactory>();
        HttpClient? httpClient = null;
        if (seedOpts.DownloadRemoteImages)
            httpClient = httpFactory.CreateClient("demo-seed");

        var imagesUsed = 0;
        var picSeed = 0;

        foreach (var album in albums)
        {
            var ev = albumTargets.First(x => x.Id == album.EventId);
            var isMain = ev.Id == evPublished.Id;
            var count = ev.Status == EventStatus.Closed
                ? 6 + rng.Next(0, 7)
                : isMain
                    ? 18
                    : 5 + rng.Next(0, 12);
            for (var p = 0; p < count && imagesUsed < imageBudget; p++)
            {
                var (bytes, contentType) = await GetImageBytesAsync(httpClient, seedOpts.DownloadRemoteImages, picSeed++,
                    settings, cancellationToken).ConfigureAwait(false);
                if (bytes.Length > settings.MaxAlbumPhotoBytes)
                    continue;

                var ext = contentType.Contains("png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpg";
                var key = $"demo/album/{album.Id}/{Guid.NewGuid():N}.{ext}";
                try
                {
                    await using var upload = new MemoryStream(bytes, writable: false);
                    await storage.PutObjectAsync(key, upload, contentType, cancellationToken).ConfigureAwait(false);
                    db.AlbumPhotos.Add(new AlbumPhotoEntity
                    {
                        Id = Guid.NewGuid(),
                        AlbumId = album.Id,
                        ObjectKey = key,
                        UploadedByUserId = leader.Id,
                        UploadedAtUtc = now.AddMinutes(-imagesUsed - p)
                    });
                    imagesUsed++;
                }
                catch (Exception ex)
                {
                    log.LogWarning(ex, "Demo album image upload failed for {Key}", key);
                }
            }

            if (imagesUsed >= imageBudget)
                break;
        }

        var newsForCovers = await db.NewsItems.Where(n => n.Title.StartsWith(MarkerPrefix) && n.Status == NewsStatus.Published)
            .OrderByDescending(n => n.CreatedAtUtc).Take(14).ToListAsync(cancellationToken).ConfigureAwait(false);
        foreach (var item in newsForCovers)
        {
            if (imagesUsed >= imageBudget)
                break;
            var (bytes, contentType) = await GetImageBytesAsync(httpClient, seedOpts.DownloadRemoteImages, picSeed++,
                settings, cancellationToken).ConfigureAwait(false);
            if (bytes.Length > settings.MaxNewsCoverBytes)
                continue;
            var ext = contentType.Contains("png", StringComparison.OrdinalIgnoreCase) ? "png" : "jpg";
            var key = $"demo/news/{item.Id}/cover.{ext}";
            try
            {
                await using var upload = new MemoryStream(bytes, writable: false);
                await storage.PutObjectAsync(key, upload, contentType, cancellationToken).ConfigureAwait(false);
                item.CoverObjectKey = key;
                imagesUsed++;
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Demo news cover skipped for {Id}", item.Id);
            }
        }

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var reports = sp.GetRequiredService<ReportPortalService>();
            var settingsTracked = await db.PortalSettings.FirstAsync(x => x.Id == DbInitializer.PortalSettingsId, cancellationToken)
                .ConfigureAwait(false);
            await reports.GenerateReportAsync(leader.Id, $"{MarkerPrefix} Сводка по закрытым мероприятиям", settingsTracked,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Demo report generation skipped.");
        }

        log.LogInformation(
            "Demo data seeded (bulk). Events: {Ev}, album images+covers uploaded (attempts): {Img}. Password unchanged from config.",
            events.Count, imagesUsed);
    }

    private static async Task<(byte[] Bytes, string ContentType)> GetImageBytesAsync(HttpClient? http, bool allowRemote,
        int seed, PortalSettings limits, CancellationToken cancellationToken)
    {
        if (allowRemote && http is not null)
        {
            var picId = (Math.Abs(seed) % 200) + 1;
            try
            {
                await using var s = await http
                    .GetStreamAsync($"https://picsum.photos/id/{picId}/800/600.jpg", cancellationToken)
                    .ConfigureAwait(false);
                await using var ms = new MemoryStream();
                await s.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
                var bytes = ms.ToArray();
                if (bytes.Length > 800 && bytes.Length < limits.MaxAlbumPhotoBytes)
                    return (bytes, "image/jpeg");
            }
            catch
            {
                /* fallback */
            }
        }

        return (TinyPng, "image/png");
    }

    private static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static EventEntity NewEvent(
        string title,
        string? description,
        string? place,
        DateTimeOffset start,
        DateTimeOffset end,
        EventStatus status,
        string leaderUserId) =>
        new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            Place = place,
            StartAtUtc = start,
            EndAtUtc = end,
            Status = status,
            NoRewards = false,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedByUserId = leaderUserId
        };

    private static EventParticipationEntity NewParticipation(
        Guid eventId,
        string userId,
        DateTimeOffset joined,
        bool? attended = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            UserId = userId,
            JoinedAtUtc = joined,
            Attended = attended
        };

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> users,
        string email,
        string password,
        Action<ApplicationUser>? configure = null,
        string? role = null,
        CancellationToken cancellationToken = default)
    {
        var existing = await users.FindByEmailAsync(email).ConfigureAwait(false);
        if (existing is not null)
        {
            configure?.Invoke(existing);
            await users.UpdateAsync(existing).ConfigureAwait(false);
            if (role is not null && !await users.IsInRoleAsync(existing, role).ConfigureAwait(false))
                await users.AddToRoleAsync(existing, role).ConfigureAwait(false);
            return existing;
        }

        var u = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };
        configure?.Invoke(u);
        var res = await users.CreateAsync(u, password).ConfigureAwait(false);
        if (!res.Succeeded)
            return null;
        if (role is not null)
            await users.AddToRoleAsync(u, role).ConfigureAwait(false);
        return u;
    }
}
