using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TadweerHub.DAL.Contexts;
using TadweerHub.DAL.Entities;

namespace TadweerHub.DAL.Seeding
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var context = scope.ServiceProvider.GetRequiredService<TadweerHubDbContext>();

            string[] roles = { "Admin", "Factory", "Workshop", "Driver" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole<int>(role));
            }

            var platformEmail = "platform@tadweerhub.local";
            var platformUser = await userManager.FindByEmailAsync(platformEmail);
            if (platformUser == null)
            {
                platformUser = new User
                {
                    UserName = platformEmail,
                    Email = platformEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "01000000001",
                    FullName = "محفظة منصة تدوير هب",
                    Role = Enums.UserRole.Admin,
                    Status = Enums.UserStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(platformUser, "Platform@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(platformUser, "Admin");
            }

            var adminEmail = "admin@gmail.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new User
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "01000000000",
                    FullName = "إدارة منصة تدوير",
                    Role = Enums.UserRole.Admin,
                    Status = Enums.UserStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(adminUser, "Admin");
            }

            if (!context.MaterialTypes.Any())
            {
                context.MaterialTypes.AddRange(
                    new MaterialType { Name = "قطن", Co2PerTon = 3.6m, WaterLPerTon = 2700m },
                    new MaterialType { Name = "جينز", Co2PerTon = 4.2m, WaterLPerTon = 3500m },
                    new MaterialType { Name = "بوليستر", Co2PerTon = 5.5m, WaterLPerTon = 60m },
                    new MaterialType { Name = "كتان", Co2PerTon = 2.1m, WaterLPerTon = 1200m },
                    new MaterialType { Name = "صوف", Co2PerTon = 6.0m, WaterLPerTon = 1800m },
                    new MaterialType { Name = "فسكوز", Co2PerTon = 3.1m, WaterLPerTon = 900m }
                );

                await context.SaveChangesAsync();
            }

            if (platformUser != null && !context.Wallets.Any(w => w.UserId == platformUser.Id))
            {
                context.Wallets.Add(new Wallet
                {
                    UserId = platformUser.Id,
                    AvailableBalance = 0m,
                    HeldBalance = 0m
                });
                await context.SaveChangesAsync();
            }

            if (adminUser != null && !context.Wallets.Any(w => w.UserId == adminUser.Id))
            {
                context.Wallets.Add(new Wallet
                {
                    UserId = adminUser.Id,
                    AvailableBalance = 0m,
                    HeldBalance = 0m
                });
                await context.SaveChangesAsync();
            }
        }
    }
}
