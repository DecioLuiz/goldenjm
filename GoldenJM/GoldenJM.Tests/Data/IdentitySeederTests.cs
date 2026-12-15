using GoldenJM.Client.Security;
using GoldenJM.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GoldenJM.Tests.Data;

// Aqui o "banco" é o EF Core InMemory: um banco falso, em memória, criado do zero
// em cada teste. Assim os testes são rápidos e nunca mexem no PostgreSQL real.
public class IdentitySeederTests
{
    private const string AdminEmail = "admin@exemplo.com";

    private static ServiceProvider CreateServices(string? adminEmail)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [IdentitySeeder.AdminEmailConfigKey] = adminEmail,
            })
            .Build();

        var databaseName = Guid.NewGuid().ToString(); // um banco novo por teste
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        return services.BuildServiceProvider();
    }

    private static async Task<ApplicationUser> CreateUserAsync(IServiceProvider services, string email)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = email, Email = email };
        var result = await userManager.CreateAsync(user);
        Assert.True(result.Succeeded);
        return user;
    }

    private static async Task<bool> IsAdminAsync(IServiceProvider services, string email)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return user is not null && await userManager.IsInRoleAsync(user, AppRoles.Admin);
    }

    [Fact]
    public async Task SemEmailConfigurado_ApenasCriaOPapelAdmin()
    {
        // Arrange
        await using var services = CreateServices(adminEmail: null);

        // Act
        await IdentitySeeder.SeedAsync(services);

        // Assert
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.True(await roleManager.RoleExistsAsync(AppRoles.Admin));
    }

    [Fact]
    public async Task ComEmailConfigurado_DaPapelAdminAoUsuario()
    {
        await using var services = CreateServices(AdminEmail);
        await CreateUserAsync(services, AdminEmail);

        await IdentitySeeder.SeedAsync(services);

        Assert.True(await IsAdminAsync(services, AdminEmail));
    }

    [Fact]
    public async Task NaoDaPapelAdmin_AOutrosUsuarios()
    {
        await using var services = CreateServices(AdminEmail);
        await CreateUserAsync(services, AdminEmail);
        await CreateUserAsync(services, "outro@exemplo.com");

        await IdentitySeeder.SeedAsync(services);

        Assert.False(await IsAdminAsync(services, "outro@exemplo.com"));
    }

    [Fact]
    public async Task UsuarioConfiguradoInexistente_NaoGeraErro()
    {
        await using var services = CreateServices("naoexiste@exemplo.com");

        // Se SeedAsync lançasse uma exceção, o teste falharia aqui.
        await IdentitySeeder.SeedAsync(services);
    }

    [Fact]
    public async Task RodarVariasVezes_NaoDuplicaNemFalha()
    {
        await using var services = CreateServices(AdminEmail);
        await CreateUserAsync(services, AdminEmail);

        await IdentitySeeder.SeedAsync(services);
        await IdentitySeeder.SeedAsync(services);

        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        Assert.Single(roleManager.Roles.Where(role => role.Name == AppRoles.Admin));
        Assert.True(await IsAdminAsync(services, AdminEmail));
    }
}
