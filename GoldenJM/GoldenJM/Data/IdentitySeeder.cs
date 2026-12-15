using GoldenJM.Client.Security;
using Microsoft.AspNetCore.Identity;

namespace GoldenJM.Data;

/// <summary>
/// Prepara os dados básicos de identidade quando o app inicia:
/// 1. Garante que o papel Admin exista no banco.
/// 2. Se a configuração "Seed:AdminEmail" estiver definida (User Secrets ou variável de
///    ambiente), dá o papel Admin a esse usuário, caso ele exista e ainda não o tenha.
/// Pode rodar a cada inicialização sem efeito colateral (é idempotente).
/// </summary>
public static class IdentitySeeder
{
    public const string AdminEmailConfigKey = "Seed:AdminEmail";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder));

        if (!await roleManager.RoleExistsAsync(AppRoles.Admin))
        {
            var created = await roleManager.CreateAsync(new IdentityRole(AppRoles.Admin));
            EnsureSucceeded(created, $"criar o papel {AppRoles.Admin}");
            logger.LogInformation("Papel {Role} criado.", AppRoles.Admin);
        }

        var adminEmail = configuration[AdminEmailConfigKey];
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            return;
        }

        var user = await userManager.FindByEmailAsync(adminEmail);
        if (user is null)
        {
            logger.LogWarning("{Key} está configurado, mas nenhum usuário com esse e-mail foi encontrado.", AdminEmailConfigKey);
            return;
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            var added = await userManager.AddToRoleAsync(user, AppRoles.Admin);
            EnsureSucceeded(added, $"atribuir o papel {AppRoles.Admin}");
            logger.LogInformation("Papel {Role} atribuído ao usuário {UserId}.", AppRoles.Admin, user.Id);
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Falha ao {action}: {errors}");
        }
    }
}
