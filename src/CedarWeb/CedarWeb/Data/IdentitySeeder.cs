using Microsoft.AspNetCore.Identity;

namespace CedarWeb.Data;

public static class IdentitySeeder
{
    public const string AdministratorRole = "Administrator";
    public const string UserRole = "User";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await EnsureRoleAsync(roleManager, AdministratorRole, logger);
        await EnsureAdminAsync(userManager, configuration, logger);
        await SeedDemoUsersAsync(roleManager, userManager, configuration, logger);
    }

    private static async Task EnsureRoleAsync(RoleManager<IdentityRole> roleManager, string role, ILogger logger)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                logger.LogWarning("创建角色失败（{Role}）：{Errors}", role, string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    private static async Task EnsureAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration, ILogger logger)
    {
        var email = configuration["Admin:Email"] ?? "admin@cedar.local";
        var password = configuration["Admin:Password"];

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, AdministratorRole))
            {
                await userManager.AddToRoleAsync(existing, AdministratorRole);
            }
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            logger.LogWarning("未配置 Admin:Password，跳过管理员种子创建（Admin:Email={Email}）", email);
            return;
        }

        var admin = new ApplicationUser
        {
            // This template signs in by UserName, and the login form uses the
            // email address as that identifier, so keep them identical.
            UserName = email,
            Email = email,
            EmailConfirmed = true,
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            logger.LogWarning("创建管理员失败：{Errors}", string.Join("; ", createResult.Errors.Select(e => e.Description)));
            return;
        }

        var roleAddResult = await userManager.AddToRoleAsync(admin, AdministratorRole);
        if (!roleAddResult.Succeeded)
        {
            logger.LogWarning("为管理员添加角色失败：{Errors}", string.Join("; ", roleAddResult.Errors.Select(e => e.Description)));
        }
    }

    private static async Task SeedDemoUsersAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        if (!int.TryParse(configuration["Demo:UserCount"], out var count) || count <= 0)
        {
            return;
        }

        // Idempotency: skip if the first demo user already exists.
        if (await userManager.FindByEmailAsync($"demo{1:D4}@example.com") is not null)
        {
            return;
        }

        await EnsureRoleAsync(roleManager, UserRole, logger);

        // Deterministic seed so repeated runs produce the same data.
        var random = new Random(20261204);
        for (var i = 1; i <= count; i++)
        {
            var email = $"demo{i:D4}@example.com";
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = random.Next(4) != 0,
                PhoneNumber = $"138{random.Next(0, 100000000):D8}",
            };

            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                logger.LogWarning("创建演示用户失败（{Email}）：{Errors}", email, string.Join("; ", result.Errors.Select(e => e.Description)));
                continue;
            }

            // A few users get roles so the roles column is exercised; every
            // 100th also gets both roles to demonstrate multi-role display.
            if (i % 100 == 0)
            {
                await userManager.AddToRoleAsync(user, AdministratorRole);
                await userManager.AddToRoleAsync(user, UserRole);
            }
            else if (i % 50 == 0)
            {
                await userManager.AddToRoleAsync(user, UserRole);
            }
        }

        logger.LogInformation("已创建 {Count} 个演示用户", count);
    }
}
