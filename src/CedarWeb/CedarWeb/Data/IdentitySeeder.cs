using Microsoft.AspNetCore.Identity;

namespace CedarWeb.Data;

public static class IdentitySeeder
{
    public const string AdministratorRole = "Administrator";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (!await roleManager.RoleExistsAsync(AdministratorRole))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(AdministratorRole));
            if (!roleResult.Succeeded)
            {
                logger.LogWarning("创建管理员角色失败：{Errors}", string.Join("; ", roleResult.Errors.Select(e => e.Description)));
            }
        }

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
}
