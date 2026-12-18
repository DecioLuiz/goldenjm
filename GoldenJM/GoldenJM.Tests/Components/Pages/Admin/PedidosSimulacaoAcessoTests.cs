using System.Net;
using AngleSharp.Html.Parser;
using GoldenJM.Client.Security;
using GoldenJM.Data;
using GoldenJM.Simulacoes;
using GoldenJM.Tests.Infraestrutura;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace GoldenJM.Tests.Components.Pages.Admin;

// Quem consegue ver a lista de pedidos de simulação (dados pessoais de clientes)?
// O login é feito de verdade, pela tela /Account/Login, como uma pessoa faria.
public class PedidosSimulacaoAcessoTests
{
    private const string Senha = "Senha-de-teste-123!";
    private const string NomeDoCliente = "Cliente Confidencial";

    /// <summary>Cria o app com um pedido salvo e um usuário (com ou sem o papel Admin).</summary>
    internal static async Task<AppDeTeste> CriarAppAsync(string email, bool admin)
    {
        var app = new AppDeTeste();
        using var scope = app.Services.CreateScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var usuario = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        Assert.True((await usuarios.CreateAsync(usuario, Senha)).Succeeded);
        if (admin)
        {
            Assert.True((await usuarios.AddToRoleAsync(usuario, AppRoles.Admin)).Succeeded);
        }

        await scope.ServiceProvider.GetRequiredService<PedidoSimulacaoService>().RegistrarAsync(new PedidoSimulacaoForm
        {
            Nome = NomeDoCliente,
            Telefone = "(31) 99986-3477",
            Servico = "Seguro",
        });

        return app;
    }

    /// <summary>Faz login pela tela de login; o navegador fica com o cookie de sessão.</summary>
    internal static async Task EntrarAsync(HttpClient navegador, string email)
    {
        var pagina = new HtmlParser().ParseDocument(await navegador.GetStringAsync("/Account/Login"));
        var form = pagina.QuerySelector("form[method='post'] input[name='_handler'][value='login']")?.ParentElement
            ?? throw new InvalidOperationException("Formulário de login não encontrado.");

        var campos = form.QuerySelectorAll("input[type='hidden']")
            .ToDictionary(campo => campo.GetAttribute("name")!, campo => campo.GetAttribute("value") ?? "");
        campos[form.QuerySelector("#Input\\.Email")!.GetAttribute("name")!] = email;
        campos[form.QuerySelector("#Input\\.Password")!.GetAttribute("name")!] = Senha;

        var resposta = await navegador.PostAsync("/Account/Login", new FormUrlEncodedContent(campos));

        // Login aceito = redirecionamento com o cookie de sessão.
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Contains(resposta.Headers.GetValues("Set-Cookie"), cookie => cookie.StartsWith(".AspNetCore.Identity.Application="));
    }

    [Fact]
    public async Task Visitante_EMandadoParaOLogin_ENaoVeOsDados()
    {
        await using var app = await CriarAppAsync("admin@exemplo.com", admin: true);
        var navegador = app.CriarNavegador();

        var resposta = await navegador.GetAsync("/admin/simulacoes");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/Account/Login", resposta.Headers.Location?.AbsolutePath);
        Assert.DoesNotContain(NomeDoCliente, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UsuarioLogadoSemPapelAdmin_EBarrado_ENaoVeOsDados()
    {
        await using var app = await CriarAppAsync("funcionario@exemplo.com", admin: false);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, "funcionario@exemplo.com");

        var resposta = await navegador.GetAsync("/admin/simulacoes");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/Account/AccessDenied", resposta.Headers.Location?.AbsolutePath);
        Assert.DoesNotContain(NomeDoCliente, await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Administrador_VeAListaDePedidos()
    {
        await using var app = await CriarAppAsync("admin@exemplo.com", admin: true);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, "admin@exemplo.com");

        var resposta = await navegador.GetAsync("/admin/simulacoes");
        var pagina = new HtmlParser().ParseDocument(await resposta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Pedidos de simulação", pagina.QuerySelector("h1")?.TextContent);
        Assert.Equal(NomeDoCliente, pagina.QuerySelector("tbody tr td:nth-child(2)")?.TextContent);
    }

    [Fact]
    public async Task AdministradorQueSaiu_NaoVeMaisOsDados()
    {
        await using var app = await CriarAppAsync("admin@exemplo.com", admin: true);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, "admin@exemplo.com");

        // Sair: o formulário de logout do menu do painel (com o token antiforgery da própria página).
        var painel = new HtmlParser().ParseDocument(await navegador.GetStringAsync("/admin/simulacoes"));
        var token = painel.QuerySelector("form[action='Account/Logout'] input[name='__RequestVerificationToken']")?.GetAttribute("value")
            ?? throw new InvalidOperationException("Formulário de logout não encontrado.");
        var saida = await navegador.PostAsync("/Account/Logout",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, saida.StatusCode);

        var resposta = await navegador.GetAsync("/admin/simulacoes");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/Account/Login", resposta.Headers.Location?.AbsolutePath);
    }
}
