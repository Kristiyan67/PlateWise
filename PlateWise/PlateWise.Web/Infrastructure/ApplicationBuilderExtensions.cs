using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlateWise.Data;
using PlateWise.Data.Models;
using PlateWise.Data.Seeding;

namespace PlateWise.Web.Infrastructure
{
    public static class ApplicationBuilderExtensions
    {
        public static async Task MigrateAndSeedAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;

            var context = services.GetRequiredService<PlateWiseDbContext>();
            await context.Database.MigrateAsync();
            await ReferenceDataSeeder.SeedAsync(context);

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            var adminEmail = app.Configuration["Seed:AdminEmail"];

            await IdentitySeeder.SeedAsync(
                roleManager,
                userManager,
                adminEmail,
                app.Configuration["Seed:AdminPassword"],
                app.Configuration["Seed:AdminDisplayName"] ?? "Administrator");

            if (app.Configuration.GetValue<bool>("Seed:SampleRecipes"))
            {
                await SampleDataSeeder.SeedAsync(context, adminEmail);
            }
        }
    }
}
