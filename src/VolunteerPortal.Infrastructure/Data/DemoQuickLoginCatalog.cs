namespace VolunteerPortal.Infrastructure.Data;

/// <summary>Список демо-аккаунтов для UI «быстрый вход» (должен совпадать с <see cref="DemoDataSeeder"/>).</summary>
public static class DemoQuickLoginCatalog
{
    public const int BatchVolunteerCount = 48;

    public static IReadOnlyList<DemoQuickLoginAccount> BuildAccounts()
    {
        var list = new List<DemoQuickLoginAccount>
        {
            new("demo.leader@volunteer.local", "Иван Руководов", "Лидер волонтёров"),
            new("demo.academic@volunteer.local", "Мария Деканова", "Деканат"),
            new("demo.student1@volunteer.local", "Алексей Волонтёров", "Студент-волонтёр"),
            new("demo.student2@volunteer.local", "Елена Участникова", "Студент-волонтёр"),
            new("demo.student.inactive@volunteer.local", "Пётр Неактивный", "Волонтёр (пауза)"),
            new("demo.pending@volunteer.local", "Олег Ожидание", "Сотрудник (без роли)"),
            new("demo.blocked@volunteer.local", "Заблок Пользователь", "Заблокирован")
        };

        var firstNames = new[]
        {
            "Анна", "Борис", "Виктор", "Галина", "Дмитрий", "Екатерина", "Жанна", "Захар", "Ирина", "Константин",
            "Людмила", "Михаил"
        };
        for (var i = 1; i <= BatchVolunteerCount; i++)
        {
            var fn = firstNames[i % firstNames.Length];
            list.Add(new($"demo.vol.{i:00}@volunteer.local", $"{fn} Пакет-{i:00}", "Студент-волонтёр"));
        }

        return list;
    }
}

public sealed record DemoQuickLoginAccount(string Email, string DisplayName, string RoleHint);
