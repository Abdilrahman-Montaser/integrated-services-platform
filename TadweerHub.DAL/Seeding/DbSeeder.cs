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
            // حساب سائق تجريبي (للتطوير فقط)
            var driverEmail = "driver@gmail.com";
            var driverUser = await userManager.FindByEmailAsync(driverEmail);
            if (driverUser == null)
            {
                driverUser = new User
                {
                    UserName = driverEmail,
                    Email = driverEmail,
                    EmailConfirmed = true,
                    PhoneNumber = "01000000001",
                    FullName = "محمود السيد",
                    Role = Enums.UserRole.Driver,
                    Status = Enums.UserStatus.Active,
                    CreatedAt = DateTime.UtcNow
                };

                var driverResult = await userManager.CreateAsync(driverUser, "Driver@123");
                if (driverResult.Succeeded)
                    await userManager.AddToRoleAsync(driverUser, "Driver");
            }

            // صف السائق في جدول Drivers (مفتاحه UserId)
            if (driverUser != null && !context.Drivers.Any(d => d.UserId == driverUser.Id))
            {
                context.Drivers.Add(new Driver
                {
                    UserId = driverUser.Id,
                    VehicleType = "سيارة ربع نقل",
                    PlateNumber = "أ ب ج 4821",
                    Governorate = "القاهرة",
                    IsAvailable = true
                });
                await context.SaveChangesAsync();
            }
        }
    }
}
