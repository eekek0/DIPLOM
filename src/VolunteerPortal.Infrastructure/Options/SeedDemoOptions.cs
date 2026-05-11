namespace VolunteerPortal.Infrastructure.Options;

/// <summary>Создание демо-пользователей и данных для ручной проверки функций (идемпотентно).</summary>
public sealed class SeedDemoOptions
{
    public const string SectionName = "SeedDemo";

    /// <summary>Включить сид при старте API (рекомендуется только Development).</summary>
    public bool Enabled { get; set; }

    /// <summary>Общий пароль для всех демо-аккаунтов.</summary>
    public string Password { get; set; } = "Demo123!";

    /// <summary>Загружать фото альбомов с picsum.photos (иначе — только локальная заглушка PNG).</summary>
    public bool DownloadRemoteImages { get; set; } = true;

    /// <summary>Верхняя граница числа загружаемых в MinIO изображений за один сид (альбомы + часть обложек новостей).</summary>
    public int MaxAlbumImagesTotal { get; set; } = 480;
}
