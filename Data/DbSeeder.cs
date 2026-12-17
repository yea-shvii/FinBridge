using Microsoft.AspNetCore.Identity;

namespace FinBridge.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var configuration = scope.ServiceProvider
            .GetRequiredService<IConfiguration>();

        var environment = scope.ServiceProvider
            .GetRequiredService<IWebHostEnvironment>();

        string[] roles = { "Customer", "Agent", "Admin" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSuccess(
                    await roleManager.CreateAsync(
                        new IdentityRole(role)));
            }
        }

        // Allow staff seeding in development or explicitly
        // enabled demonstration environments.
        if (environment.IsDevelopment() ||
            configuration.GetValue<bool>("Demo:Enabled"))
        {
            await CreateUserAsync(
                userManager,
                "admin@example.com",
                configuration["SeedUsers:AdminPassword"],
                "Admin"
            );

            await CreateUserAsync(
                userManager,
                "agent@example.com",
                configuration["SeedUsers:AgentPassword"],
                "Agent"
            );
        }
    }

    private static async Task CreateUserAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string? password,
        string role)
    {
        if (string.IsNullOrWhiteSpace(password))
            return;

        var existingUser =
            await userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            if (!await userManager.IsInRoleAsync(
                existingUser, role))
            {
                throw new InvalidOperationException(
                    $"Seed account conflict: {email}");
            }

            return;
        }

        var user = new IdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        EnsureSuccess(
            await userManager.CreateAsync(user, password));

        EnsureSuccess(
            await userManager.AddToRoleAsync(user, role));
    }

    private static void EnsureSuccess(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ",
                    result.Errors.Select(e => e.Description)));
        }
    }
}