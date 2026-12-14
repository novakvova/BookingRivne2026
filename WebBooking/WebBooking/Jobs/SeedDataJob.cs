using Quartz;
using WebBooking.Abstract;

namespace WebBooking.Jobs;

/// <summary>
/// Quartz-задача: при старті застосунку викликає <see cref="ISeedService"/>
/// (міграції, ролі, тестові користувачі). Quartz створює окремий DI-scope на кожне виконання.
/// </summary>
[DisallowConcurrentExecution]
public class SeedDataJob(ISeedService seedService, ILogger<SeedDataJob> logger) : IJob
{
    public static readonly JobKey Key = new(nameof(SeedDataJob));

    // Quartz 4: Execute повертає ValueTask і отримує CancellationToken окремим параметром
    public async ValueTask Execute(IJobExecutionContext jobContext, CancellationToken ct)
    {
        logger.LogInformation("Seed: старт");
        try
        {
            await seedService.MigrateAsync(ct);
            await seedService.SeedRolesAsync(ct);
            await seedService.SeedUsersAsync(ct);
            logger.LogInformation("Seed: завершено");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Seed: помилка при заповненні БД");
            // Повідомляємо Quartz про помилку (без повторного запуску)
            throw new JobExecutionException(ex);
        }
    }
}
