using Microsoft.AspNetCore.Identity;
namespace TaskFlow.Web.Data
{
    public static class DataSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceprovider)
        {
            using var scope = serviceprovider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Models.AppUser>>();
            string[] roles = new string[] { "Admin", "User", "Moderator" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));
            }

            string adminEmail = Environment.GetEnvironmentVariable("ADMIN_EMAIL");
            string adminPasword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD");
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new Models.AppUser()
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator"
                };
                var result = await userManager.CreateAsync(adminUser, adminPasword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
                foreach (var error in result.Errors)
                {
                    System.Console.WriteLine(error.Description);
                }
            }

            var moderatorEmail = Environment.GetEnvironmentVariable("MODERATOR_EMAIL");
            var moderatorPassword = Environment.GetEnvironmentVariable("MODERATOR_PASSWORD");
            var moderatorUser = await userManager.FindByEmailAsync(moderatorEmail);
            if (moderatorUser == null)
            {
                moderatorUser = new Models.AppUser
                {
                    UserName = moderatorEmail,
                    Email = moderatorEmail,
                    FullName = "Moderator User"
                };
                var result = await userManager.CreateAsync(moderatorUser, moderatorPassword);
                if (result.Succeeded)
                {
                    if (!await userManager.IsInRoleAsync(moderatorUser, "Moderator"))
                    {
                        await userManager.AddToRoleAsync(moderatorUser, "Moderator");
                    }
                }
                else
                {
                    foreach (var error in result.Errors)
                        Console.WriteLine(error.Description);
                }
            }

        }
    }
}