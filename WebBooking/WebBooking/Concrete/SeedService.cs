using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using WebBooking.Abstract;
using WebBooking.Data;
using WebBooking.Data.Entities.Identity;
using WebBooking.Mappers;
using WebBooking.Models.Seeder;
using WebBooking.Security;

namespace WebBooking.Concrete;

public class SeedService(
    BookingDbContext context,
    RoleManager<RoleEntity> roleManager,
    UserManager<UserEntity> userManager,
    IImageService imageService,
    AccountMapper mapper,
    ILogger<SeedService> logger) : ISeedService
{
    public async Task MigrateAsync(CancellationToken ct = default)
    {
        await context.Database.MigrateAsync(ct);
        logger.LogInformation("Seed: міграції застосовано");
    }

    public async Task SeedRolesAsync(CancellationToken ct = default)
    {
        foreach (var roleName in Roles.ListRoles())
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            await roleManager.CreateAsync(new RoleEntity(roleName));
            logger.LogInformation("Seed: створено роль {Role}", roleName);
        }
    }

    public async Task SeedUsersAsync(CancellationToken ct = default)
    {
        if (await context.Users.AnyAsync(ct))
            return;

        var jsonFile = Path.Combine(AppContext.BaseDirectory, "JsonData", "users.json");
        if (!File.Exists(jsonFile))
        {
            logger.LogWarning("Seed: файл {File} не знайдено", jsonFile);
            return;
        }

        var jsonData = await File.ReadAllTextAsync(jsonFile, Encoding.UTF8, ct);
        var users = JsonSerializer.Deserialize<List<SeederUserModel>>(jsonData) ?? [];

        var created = 0;
        foreach (var user in users)
        {
            var entity = mapper.ToUserEntity(user);
            entity.EmailConfirmed = true;

            if (!string.IsNullOrEmpty(user.ImagePath))
            {
                try
                {
                    entity.Image = await imageService.SaveImageFromUrlAsync(user.ImagePath);
                }
                catch (Exception ex)
                {
                    // Немає інтернету чи сервіс фото недоступний — створюємо користувача без фото
                    logger.LogWarning(ex, "Seed: не вдалося завантажити фото для {Email}", user.Email);
                }
            }

            var result = await userManager.CreateAsync(entity, user.Password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Seed: не вдалося створити {Email}: {Errors}",
                    user.Email, string.Join("; ", result.Errors.Select(e => e.Description)));
                if (!string.IsNullOrEmpty(entity.Image))
                    await imageService.RemoveImageAsync(entity.Image);
                continue;
            }

            foreach (var role in user.Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    logger.LogWarning("Seed: роль {Role} не існує (користувач {Email})", role, user.Email);
                    continue;
                }
                await userManager.AddToRoleAsync(entity, role);
            }
            created++;
        }
        logger.LogInformation("Seed: додано користувачів: {Count} з {Total}", created, users.Count);
    }
}
