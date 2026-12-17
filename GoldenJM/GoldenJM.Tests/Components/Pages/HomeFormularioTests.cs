using System.Net;
using AngleSharp.Html.Parser;
using GoldenJM.Tests.Infraestrutura;
using Microsoft.EntityFrameworkCore;

namespace GoldenJM.Tests.Components.Pages;

// Testes de INTEGRAÇÃO: fazem o que o navegador faz (abrir a home, ler o formulário,
// enviar) passando por todo o pipeline do ASP.NET Core: antiforgery, validação,
// banco, redirecionamento e limite de envios.
// Cada teste cria o próprio app (e o próprio banco em memória), para não interferir nos outros.
public class HomeFormularioTests
{
    /// <summary>Abre a home e monta os campos do formulário, com os nomes e o token que a página entregou.</summary>
    private static async Task<Dictionary<string, string>> AbrirFormularioAsync(HttpClient navegador)
    {
        var html = await navegador.GetStringAsync("/");
        var pagina = new HtmlParser().ParseDocument(html);
        var form = pagina.QuerySelector("#contato form") ?? throw new InvalidOperationException("Formulário não encontrado na home.");

        string Nome(string id) => form.QuerySelector($"#{id}")?.GetAttribute("name")
            ?? throw new InvalidOperationException($"Campo #{id} sem name.");
        string Oculto(string name) => form.QuerySelector($"input[name='{name}']")?.GetAttribute("value")
            ?? throw new InvalidOperationException($"Campo oculto {name} não encontrado.");

        return new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Oculto("__RequestVerificationToken"),
            ["_handler"] = Oculto("_handler"),
            [Nome("f-nome")] = "Maria Souza",
            [Nome("f-tel")] = "(31) 99986-3477",
            [Nome("f-servico")] = "Antecipação do FGTS",
            [Nome("f-email")] = "",
            [Nome("f-msg")] = "Quero antecipar o saque-aniversário.",
            [Nome("f-site")] = "",
        };
    }

    private static Task<HttpResponseMessage> EnviarAsync(HttpClient navegador, Dictionary<string, string> campos) =>
        navegador.PostAsync("/", new FormUrlEncodedContent(campos));

    private static string CampoPorId(Dictionary<string, string> campos, string sufixo) =>
        campos.Keys.Single(chave => chave.EndsWith(sufixo, StringComparison.Ordinal));

    [Fact]
    public async Task Home_AbreComAberturaFormularioENavbar()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();

        var resposta = await navegador.GetAsync("/");
        var pagina = new HtmlParser().ParseDocument(await resposta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("160", pagina.QuerySelector("section.cine")?.GetAttribute("data-frames-total"));
        Assert.NotNull(pagina.QuerySelector("header.topo a[href='Account/Login']"));
        Assert.NotNull(pagina.QuerySelector("#contato form"));
        Assert.NotNull(pagina.QuerySelector("footer.rodape"));
    }

    [Fact]
    public async Task EnvioValido_SalvaOPedidoERedirecionaParaAConfirmacao()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);

        var resposta = await EnviarAsync(navegador, campos);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal("/?simulacao=enviada#contato", resposta.Headers.Location?.PathAndQueryFragment());

        var salvo = Assert.Single(await app.NoBancoAsync(db => db.PedidosSimulacao.ToListAsync()));
        Assert.Equal("Maria Souza", salvo.Nome);
        Assert.Equal("31999863477", salvo.Telefone);
        Assert.Equal("Antecipação do FGTS", salvo.Servico);
        Assert.Null(salvo.Email); // e-mail em branco é aceito e salvo como vazio
    }

    [Fact]
    public async Task PaginaDeConfirmacao_MostraMensagemDeRecebido()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();

        var html = await navegador.GetStringAsync("/?simulacao=enviada");
        var pagina = new HtmlParser().ParseDocument(html);

        Assert.Equal("Recebemos seu pedido", pagina.QuerySelector("#contato [role='status'] h3")?.TextContent);
        Assert.Null(pagina.QuerySelector("#contato form"));
    }

    [Fact]
    public async Task TelefoneInvalido_MostraErroENaoSalva()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);
        campos[CampoPorId(campos, "Telefone")] = "123";

        var resposta = await EnviarAsync(navegador, campos);
        var pagina = new HtmlParser().ParseDocument(await resposta.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(
            "Informe um telefone com DDD, por exemplo (31) 99999-9999.",
            pagina.QuerySelector("#contato .validation-message")?.TextContent);
        Assert.Equal(0, await app.NoBancoAsync(db => db.PedidosSimulacao.CountAsync()));
    }

    [Fact]
    public async Task ServicoForaDaLista_NaoSalva()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);
        campos[CampoPorId(campos, "Servico")] = "<script>alert(1)</script>";

        var resposta = await EnviarAsync(navegador, campos);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal(0, await app.NoBancoAsync(db => db.PedidosSimulacao.CountAsync()));
    }

    [Fact]
    public async Task CampoAntiRoboPreenchido_FingeSucessoMasNaoSalva()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);
        campos[CampoPorId(campos, "Site")] = "https://spam.exemplo";

        var resposta = await EnviarAsync(navegador, campos);

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Equal(0, await app.NoBancoAsync(db => db.PedidosSimulacao.CountAsync()));
    }

    [Fact]
    public async Task EnvioSemTokenAntiforgery_ERecusado()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);
        campos.Remove("__RequestVerificationToken"); // como um site malicioso tentaria enviar

        var resposta = await EnviarAsync(navegador, campos);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await app.NoBancoAsync(db => db.PedidosSimulacao.CountAsync()));
    }

    [Fact]
    public async Task SextoEnvioSeguido_EBloqueadoPeloLimiteDeEnvios()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();
        var campos = await AbrirFormularioAsync(navegador);

        for (var i = 1; i <= 5; i++)
        {
            var permitido = await EnviarAsync(navegador, campos);
            Assert.Equal(HttpStatusCode.Redirect, permitido.StatusCode);
        }

        var bloqueado = await EnviarAsync(navegador, campos);

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.Equal(5, await app.NoBancoAsync(db => db.PedidosSimulacao.CountAsync()));
    }

    [Fact]
    public async Task VisitasNaHome_NaoSaoLimitadas()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();

        for (var i = 0; i < 8; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await navegador.GetAsync("/")).StatusCode);
        }
    }

    [Fact]
    public async Task ListaDePedidosNoPainel_SemLogin_RedirecionaParaOLogin()
    {
        await using var app = new AppDeTeste();
        var navegador = app.CriarNavegador();

        var resposta = await navegador.GetAsync("/admin/simulacoes");

        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.StartsWith("/Account/Login", resposta.Headers.Location?.AbsolutePath);
    }
}

internal static class UriExtensions
{
    /// <summary>Caminho + query + fragmento, aceitando Location absoluta ou relativa.</summary>
    public static string PathAndQueryFragment(this Uri uri) =>
        uri.IsAbsoluteUri ? uri.PathAndQuery + uri.Fragment : uri.OriginalString;
}
