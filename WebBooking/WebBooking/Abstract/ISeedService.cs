namespace WebBooking.Abstract;

/// <summary>Ініціалізація БД при старті. Методи ідемпотентні.</summary>
public interface ISeedService
{
    /// <summary>Застосовує непроведені міграції EF Core.</summary>
    Task MigrateAsync(CancellationToken ct = default);

    /// <summary>Створює ролі з <see cref="Security.Roles"/>, яких ще немає в БД.</summary>
    Task SeedRolesAsync(CancellationToken ct = default);
}
