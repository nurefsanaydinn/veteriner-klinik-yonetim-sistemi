using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinik.Data
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync(
            IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = serviceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            var configuration = serviceProvider
                .GetRequiredService<IConfiguration>();

            string[] roller = { "Admin", "Veteriner", "Üye" };

            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    var sonuc = await roleManager.CreateAsync(
                        new IdentityRole(rol));

                    if (!sonuc.Succeeded)
                    {
                        throw new InvalidOperationException(
                            $"{rol} rolü oluşturulamadı.");
                    }
                }
            }

            var adminEmail = configuration["AdminSettings:Email"];
            var adminPassword = configuration["AdminSettings:Password"];

            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(adminEmail);

            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var sonuc = await userManager.CreateAsync(
                    admin, adminPassword);

                if (!sonuc.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Admin hesabı oluşturulamadı: " +
                        string.Join(", ", sonuc.Errors
                            .Select(e => e.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                var sonuc = await userManager.AddToRoleAsync(
                    admin, "Admin");

                if (!sonuc.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Admin rolü atanamadı.");
                }
            }
        }
    }
}