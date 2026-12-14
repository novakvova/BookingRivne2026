using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebBooking.Data.Entities.Identity;

namespace WebBooking.Data;

public class BookingDbContext(DbContextOptions<BookingDbContext> options)
    : IdentityDbContext<UserEntity, RoleEntity, long,
        IdentityUserClaim<long>, UserRoleEntity, UserLoginEntity,
        IdentityRoleClaim<long>, IdentityUserToken<long>>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Спочатку стандартний маппінг Identity, далі наші уточнення
        base.OnModelCreating(builder);

        builder.Entity<UserRoleEntity>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId);

        builder.Entity<UserRoleEntity>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId);

        builder.Entity<UserLoginEntity>(b =>
        {
            b.HasOne(l => l.User)
                .WithMany(u => u.UserLogins)
                .HasForeignKey(l => l.UserId)
                .IsRequired();
        });

        builder.Entity<UserEntity>().ToTable("tblUsers");
        builder.Entity<RoleEntity>().ToTable("tblRoles");
        builder.Entity<UserRoleEntity>().ToTable("tblUserRoles");
        builder.Entity<UserLoginEntity>().ToTable("tblUserLogins");
        builder.Entity<IdentityUserClaim<long>>().ToTable("tblUserClaims");
        builder.Entity<IdentityRoleClaim<long>>().ToTable("tblRoleClaims");
        builder.Entity<IdentityUserToken<long>>().ToTable("tblUserTokens");
    }
}
