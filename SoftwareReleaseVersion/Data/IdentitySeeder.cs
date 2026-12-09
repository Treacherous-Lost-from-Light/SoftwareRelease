using Microsoft.AspNetCore.Identity;

namespace SoftwareReleaseVersion.Data
{
    public static class IdentitySeeder{
        public static async Task SeedAsync(IServiceProvider services){
          var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
          var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

            string[] roles = {
                "Administrator",
                "Developer",
                "ReleaseManager",
            };

            foreach (var role in roles){
                if (!await roleManager.RoleExistsAsync(role)){
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
            string adminEmail = "admin@hi.com";
            string adminPassword = "Admin@123";

            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(admin, adminPassword);


                if (!result.Succeeded)
                {
                    throw new Exception(
                        string.Join(", ", result.Errors.Select(e => e.Description))
                        );
                }
            }
            if(!await userManager.IsInRoleAsync(admin, "Administrator"))
                await userManager.AddToRoleAsync(admin, "Administrator");
            
        }
    }
}
