using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.EntityFrameworkCore;
using static GoldenJM.Tests.Components.Pages.Admin.PedidosSimulacaoAcessoTests;

namespace GoldenJM.Tests.Components.Pages.Admin;

// Os formulários do painel, do jeito que o navegador os envia: marcar um pedido como
// respondido e uma notificação como lida.
public class AcoesDoPainelTests
{
    private const string Email = "usuario@exemplo.com";

    private static async Task<IHtmlDocument> AbrirAsync(HttpClient navegador, string url) =>
        new HtmlParser().ParseDocument(await navegador.GetStringAsync(url));

    /// <summary>Campos escondidos do formulário (token antiforgery, id...), mais os extras.</summary>
    private static FormUrlEncodedContent Campos(IParentNode pagina, string action, params (string Nome, string Valor)[] extras) =>
        new(pagina.QuerySelectorAll($"form[action='{action}'] input[type='hidden']")
            .Select(campo => (Nome: campo.GetAttribute("name")!, Valor: campo.GetAttribute("value")!))
            .Concat(extras)
            .Select(campo => KeyValuePair.Create(campo.Nome, campo.Valor)));

    [Fact]
    public async Task Respondido_MarcarEDesmarcar_AtualizaACaixa()
    {
        await using var app = await CriarAppAsync(Email, admin: true);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, Email);

        var pagina = await AbrirAsync(navegador, "/admin/simulacoes");
        Assert.False(pagina.QuerySelector("input[name='respondido']")!.HasAttribute("checked"));

        var resposta = await navegador.PostAsync("/admin/simulacoes/respondido",
            Campos(pagina, "admin/simulacoes/respondido", ("respondido", "true")));
        Assert.Equal("/admin/simulacoes?pagina=1", resposta.Headers.Location?.OriginalString);
        pagina = await AbrirAsync(navegador, "/admin/simulacoes");
        Assert.True(pagina.QuerySelector("input[name='respondido']")!.HasAttribute("checked"));

        // Caixa desmarcada: o navegador simplesmente não envia o campo.
        await navegador.PostAsync("/admin/simulacoes/respondido", Campos(pagina, "admin/simulacoes/respondido"));
        pagina = await AbrirAsync(navegador, "/admin/simulacoes");
        Assert.False(pagina.QuerySelector("input[name='respondido']")!.HasAttribute("checked"));
    }

    [Fact]
    public async Task NovoPedido_ApareceNoContadorENaLista_ESomeAoMarcarComoLida()
    {
        await using var app = await CriarAppAsync(Email, admin: true);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, Email);

        // O contador aparece em qualquer tela do painel, inclusive no Início.
        Assert.Equal("1 não lidas", (await AbrirAsync(navegador, "/admin")).QuerySelector(".contador")?.TextContent);
        var pagina = await AbrirAsync(navegador, "/admin/notificacoes");
        Assert.Equal("Novo pedido de simulação de Cliente Confidencial", pagina.QuerySelector("main li a")?.TextContent);

        await navegador.PostAsync("/admin/notificacoes/lida", Campos(pagina, "admin/notificacoes/lida"));

        pagina = await AbrirAsync(navegador, "/admin/notificacoes");
        Assert.Null(pagina.QuerySelector(".contador"));
        Assert.Null(pagina.QuerySelector("main li"));
    }

    [Theory]
    [InlineData("/admin/simulacoes/respondido")]
    [InlineData("/admin/notificacoes/lida")]
    public async Task SemTokenAntiforgery_ERecusado(string url)
    {
        await using var app = await CriarAppAsync(Email, admin: true);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, Email);

        var resposta = await navegador.PostAsync(url, new FormUrlEncodedContent(
            new Dictionary<string, string> { ["id"] = "1", ["pagina"] = "1", ["respondido"] = "true" }));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.False(await app.NoBancoAsync(db => db.PedidosSimulacao.AnyAsync(p => p.Respondido)));
        Assert.False(await app.NoBancoAsync(db => db.Notificacoes.AnyAsync(n => n.Lida)));
    }

    [Theory]
    [InlineData("/admin/simulacoes/respondido")]
    [InlineData("/admin/notificacoes/lida")]
    public async Task UsuarioSemPapelAdmin_EBarrado(string url)
    {
        await using var app = await CriarAppAsync(Email, admin: false);
        var navegador = app.CriarNavegador();
        await EntrarAsync(navegador, Email);

        var resposta = await navegador.PostAsync(url, new FormUrlEncodedContent(
            new Dictionary<string, string> { ["id"] = "1", ["pagina"] = "1", ["respondido"] = "true" }));

        Assert.Equal("/Account/AccessDenied", resposta.Headers.Location?.AbsolutePath);
        Assert.False(await app.NoBancoAsync(db => db.PedidosSimulacao.AnyAsync(p => p.Respondido)));
    }
}
