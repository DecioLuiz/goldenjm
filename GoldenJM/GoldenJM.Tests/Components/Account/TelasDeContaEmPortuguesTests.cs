using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using GoldenJM.Components.Account;
using GoldenJM.Data;
using GoldenJM.Tests.Infraestrutura;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace GoldenJM.Tests.Components.Account;

// As telas de conta (login etc.) vieram do modelo em inglês e foram traduzidas.
// Estes testes conferem a tela de login e as mensagens de erro do Identity.
public class TelasDeContaEmPortuguesTests
{
    private static async Task<IHtmlDocument> AbrirAsync(HttpClient navegador, string endereco) =>
        new HtmlParser().ParseDocument(await navegador.GetStringAsync(endereco));

    /// <summary>Envia o formulário de login com o e-mail e a senha informados.</summary>
    private static async Task<IHtmlDocument> TentarEntrarAsync(HttpClient navegador, string email, string senha)
    {
        var pagina = await AbrirAsync(navegador, "/Account/Login");
        var form = pagina.QuerySelector("input[name='_handler'][value='login']")!.ParentElement!;
        var campos = form.QuerySelectorAll("input[type='hidden']")
            .ToDictionary(campo => campo.GetAttribute("name")!, campo => campo.GetAttribute("value") ?? "");
        campos["Input.Email"] = email;
        campos["Input.Password"] = senha;

        var resposta = await navegador.PostAsync("/Account/Login", new FormUrlEncodedContent(campos));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode); // sem login: a página volta com a mensagem
        return new HtmlParser().ParseDocument(await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_EstaEmPortugues()
    {
        await using var app = new AppDeTeste();
        var pagina = await AbrirAsync(app.CriarNavegador(), "/Account/Login");

        Assert.Equal("Entrar", pagina.QuerySelector("h1")?.TextContent);
        Assert.Equal("E-mail", pagina.QuerySelector("label[for='Input.Email']")?.TextContent);
        Assert.Equal("Senha", pagina.QuerySelector("label[for='Input.Password']")?.TextContent);
        Assert.Equal("Entrar", pagina.QuerySelector("button[type='submit'].btn-primary")?.TextContent.Trim());
        Assert.NotNull(pagina.QuerySelector("a[href='Account/ForgotPassword']"));
    }

    [Fact]
    public async Task Login_SemServicoExterno_NaoMostraAColunaDeOutrosServicos()
    {
        await using var app = new AppDeTeste();
        var pagina = await AbrirAsync(app.CriarNavegador(), "/Account/Login");

        Assert.DoesNotContain("outro serviço", pagina.Body!.TextContent);
    }

    [Fact]
    public async Task Login_ComSenhaErrada_MostraErroEmPortuguesComEstiloDeErro()
    {
        await using var app = new AppDeTeste();

        var pagina = await TentarEntrarAsync(app.CriarNavegador(), "ninguem@exemplo.com", "senha-errada");

        // O estilo vermelho (alert-danger) depende da mensagem começar com "Erro".
        var alerta = pagina.QuerySelector("div.alert[role='alert']");
        Assert.NotNull(alerta);
        Assert.Contains("alert-danger", alerta.ClassList);
        Assert.Equal("Erro: e-mail ou senha inválidos.", alerta.TextContent.Trim());
    }

    [Fact]
    public async Task Login_ComCamposVazios_MostraValidacaoEmPortugues()
    {
        await using var app = new AppDeTeste();

        var pagina = await TentarEntrarAsync(app.CriarNavegador(), "", "");
        var mensagens = pagina.QuerySelectorAll(".validation-message").Select(m => m.TextContent).ToList();

        Assert.Contains("Informe o e-mail.", mensagens);
        Assert.Contains("Informe a senha.", mensagens);
    }

    [Fact]
    public async Task Identity_UsaAsMensagensEmPortugues()
    {
        await using var app = new AppDeTeste();
        using var scope = app.Services.CreateScope();
        Assert.IsType<IdentityErrorDescriberPtBr>(scope.ServiceProvider.GetRequiredService<IdentityErrorDescriber>());

        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var resultado = await usuarios.CreateAsync(
            new ApplicationUser { UserName = "fraca@exemplo.com", Email = "fraca@exemplo.com" }, "abc");

        var erros = resultado.Errors.Select(erro => erro.Description).ToList();
        Assert.False(resultado.Succeeded);
        Assert.Contains("A senha deve ter pelo menos 6 caracteres.", erros);
        Assert.Contains("A senha deve ter pelo menos uma letra maiúscula (A-Z).", erros);
        Assert.Contains("A senha deve ter pelo menos um número (0-9).", erros);
    }

    [Fact]
    public void TodasAsMensagensDoIdentity_ForamTraduzidas()
    {
        // Se uma versão nova do Identity criar uma mensagem que não traduzimos,
        // ela apareceria em inglês: este teste avisa.
        var metodosSemTraducao = typeof(IdentityErrorDescriber)
            .GetMethods()
            .Where(metodo => metodo.ReturnType == typeof(IdentityError) && metodo.IsVirtual)
            .Where(metodo => metodo.DeclaringType == typeof(IdentityErrorDescriber)
                && typeof(IdentityErrorDescriberPtBr).GetMethod(metodo.Name, metodo.GetParameters().Select(p => p.ParameterType).ToArray())!.DeclaringType != typeof(IdentityErrorDescriberPtBr))
            .Select(metodo => metodo.Name)
            .ToList();

        Assert.Empty(metodosSemTraducao);
    }
}
