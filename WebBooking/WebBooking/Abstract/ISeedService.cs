namespace WebBooking.Abstract;

/// <summary>
/// Ініціалізація БД: міграції та початкові дані.
/// Кожен метод ідемпотентний — повторний виклик нічого не дублює.
/// </summary>
public interface ISeedService
{
    /// <summary>Застосовує всі непроведені міграції EF Core.</summary>
    Task MigrateAsync(CancellationToken ct = default);

    /// <summary>Створює ролі з <see cref="Security.Roles"/>, яких ще немає в БД.</summary>
    Task SeedRolesAsync(CancellationToken ct = default);

    /// <summary>Додає тестових користувачів з JsonData/users.json, якщо таблиця користувачів порожня.</summary>
    Task SeedUsersAsync(CancellationToken ct = default);
}
