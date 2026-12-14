using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebBooking.Abstract;
using WebBooking.Data;
using WebBooking.Data.Entities.Identity;
using WebBooking.Security;

namespace WebBooking.Concrete;

public class SeedService(
    BookingDbContext context,
    RoleManager<RoleEntity> roleManager,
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
}
