using GoldenJM.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GoldenJM.Tests.Infraestrutura;

/// <summary>
/// Sobe o GoldenJM inteiro em memória (sem abrir porta de rede) para testes de integração.
/// Troca o PostgreSQL por um banco em memória, novo a cada instância: os testes nunca
/// tocam no banco real e não dependem do Docker.
/// (App é um componente público do projeto do servidor, usado só como "marcador" do assembly.)
/// </summary>
public sealed class AppDeTeste : WebApplicationFactory<GoldenJM.Components.App>
{
    private readonly string nomeDoBanco = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Valores só para o app iniciar; o banco de verdade é substituído abaixo.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=nao-usado-nos-testes");
        builder.UseSetting("Seed:AdminEmail", "");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(nomeDoBanco));
        });
    }

    /// <summary>Cliente HTTP que guarda cookies e NÃO segue redirecionamentos (para podermos conferi-los).</summary>
    public HttpClient CriarNavegador() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    /// <summary>Executa uma consulta no banco em memória do app.</summary>
    public async Task<T> NoBancoAsync<T>(Func<ApplicationDbContext, Task<T>> consulta)
    {
        using var scope = Services.CreateScope();
        return await consulta(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }
}
