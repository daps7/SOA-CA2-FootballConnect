using FootballConnect.Constants;
using FootballConnect.Models;
using Microsoft.AspNetCore.Identity;

namespace FootballConnect.Data;

public static class IdentitySeeder
{
    public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        string[] roles = [RoleNames.Admin, RoleNames.Manager, RoleNames.Player];

        foreach (var role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded && !await roleManager.RoleExistsAsync(role))
            {
                throw new InvalidOperationException($"Failed to create role: {role}");
            }
        }
    }

    public static async Task SeedAdminAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        var email = configuration["Admin:Email"]?.Trim();
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await context.Database.BeginTransactionAsync();

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, RoleNames.Admin))
            {
                throw new InvalidOperationException("Administrator email is already in use.");
            }

            return;
        }

        var admin = new ApplicationUser
        {
            FirstName = "System",
            LastName = "Administrator",
            Email = email,
            UserName = email
        };

        var result = await userManager.CreateAsync(admin, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Description)));
        }

        var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Admin);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Failed to assign administrator role.");
        }

        await transaction.CommitAsync();
    }
}
