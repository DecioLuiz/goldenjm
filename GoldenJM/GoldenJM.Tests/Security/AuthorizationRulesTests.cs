using System.Reflection;
using GoldenJM.Client.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;

namespace GoldenJM.Tests.Security;

// Testes de SEGURANÇA que olham a "estrutura" do código (via reflexão), sem abrir páginas.
// Eles protegem contra esquecimentos, por exemplo: criar uma página nova do painel
// fora da pasta Admin, sem a regra [Authorize(Roles = Admin)].
public class AuthorizationRulesTests
{
    private static readonly Assembly ClientAssembly = typeof(GoldenJM.Client.Pages.NotFound).Assembly;
    private static readonly Assembly ServerAssembly = typeof(GoldenJM.Data.ApplicationUser).Assembly;

    // "Página" = componente com @page, que vira um [Route] depois de compilado.
    private static IEnumerable<Type> AllPages() =>
        new[] { ClientAssembly, ServerAssembly }
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.GetCustomAttributes<RouteAttribute>().Any());

    private static IEnumerable<string> RoutesOf(Type page) =>
        page.GetCustomAttributes<RouteAttribute>().Select(route => route.Template);

    private static bool RequiresAdmin(Type page) =>
        page.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Any(attribute => (attribute.Roles ?? "")
                .Split(',', StringSplitOptions.TrimEntries)
                .Contains(AppRoles.Admin));

    private static bool RequiresLogin(Type page) =>
        page.GetCustomAttributes<AuthorizeAttribute>(inherit: true).Any();

    [Fact]
    public void TodaPaginaComRotaAdmin_ExigePapelAdmin()
    {
        var adminPages = AllPages()
            .Where(page => RoutesOf(page).Any(route => route.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        // Garante que o teste realmente encontrou páginas (senão passaria "sem testar nada").
        Assert.NotEmpty(adminPages);

        var unprotected = adminPages.Where(page => !RequiresAdmin(page)).Select(page => page.FullName);
        Assert.Empty(unprotected);
    }

    // Há páginas do painel nos dois projetos: no Client (WebAssembly) e no servidor
    // (as que acessam o banco diretamente, como os pedidos de simulação).
    [Theory]
    [InlineData("GoldenJM.Client.Pages.Admin")]
    [InlineData("GoldenJM.Components.Pages.Admin")]
    public void TodaPaginaDaPastaAdmin_TemRotaComecandoEmAdmin(string adminNamespace)
    {
        var pagesInAdminFolder = AllPages()
            .Where(page => page.Namespace == adminNamespace)
            .ToList();

        Assert.NotEmpty(pagesInAdminFolder);

        var wrongRoute = pagesInAdminFolder
            .Where(page => RoutesOf(page).Any(route => !route.StartsWith("/admin", StringComparison.OrdinalIgnoreCase)))
            .Select(page => page.FullName);
        Assert.Empty(wrongRoute);
    }

    [Theory]
    [InlineData(typeof(GoldenJM.Components.Account.Pages.Register))]
    [InlineData(typeof(GoldenJM.Components.Account.Pages.RegisterConfirmation))]
    [InlineData(typeof(GoldenJM.Components.Pages.Admin.PedidosSimulacao))] // dados pessoais de clientes
    public void PaginasComDadosSensiveis_ExigemPapelAdmin(Type page)
    {
        Assert.True(RequiresAdmin(page), $"{page.Name} deveria exigir o papel {AppRoles.Admin}.");
    }

    [Theory]
    [InlineData(typeof(GoldenJM.Components.Pages.Home))]
    [InlineData(typeof(GoldenJM.Client.Pages.NotFound))]
    [InlineData(typeof(GoldenJM.Components.Account.Pages.Login))]
    [InlineData(typeof(GoldenJM.Components.Account.Pages.ForgotPassword))]
    [InlineData(typeof(GoldenJM.Components.Account.Pages.AccessDenied))]
    public void PaginasPublicas_NaoExigemLogin(Type page)
    {
        Assert.False(RequiresLogin(page), $"{page.Name} deveria ser pública.");
    }
}
