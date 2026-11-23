using Microsoft.AspNetCore.Identity;
using SmartSociety.Models;

namespace SmartSociety.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAndAdminAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var roles = new[]
            {
              "Admin",
              "Resident",
              "Guard",
              "MaintenanceStaff"
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(
                        new IdentityRole(role));
                }
            }

            // Admin credentials come from configuration (user secrets / environment variables),
            // never from source code. Set AdminAccount:Password before first run.
            var config = serviceProvider.GetRequiredService<IConfiguration>();
            string adminEmail = config["AdminAccount:Email"] ?? "admin@smartsociety.com";
            string? adminPassword = config["AdminAccount:Password"];

            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null && string.IsNullOrWhiteSpace(adminPassword))
            {
                serviceProvider.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("DbInitializer")
                    .LogWarning("No admin account exists and AdminAccount:Password is not configured. Skipping admin creation.");
                return;
            }

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(
                    adminUser,
                    adminPassword!);

                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(
                        adminUser,
                        "Admin");
                }
            }
        }
    }
}