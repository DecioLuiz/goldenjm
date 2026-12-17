using Bunit;
using GoldenJM.Client.Layout;
using GoldenJM.Client.Security;

namespace GoldenJM.Tests.Client.Layout;

// AddAuthorization() é do bUnit: simula quem está "logado" no teste,
// sem precisar de banco de dados nem de tela de login de verdade.
public class PublicNavMenuTests : BunitContext
{
    [Fact]
    public void Visitante_VeLinkDeLogin()
    {
        // Arrange: ninguém logado
        AddAuthorization();

        // Act
        var menu = Render<PublicNavMenu>();

        // Assert
        Assert.Equal("Login", menu.Find("a[href='Account/Login']").TextContent);
        Assert.Empty(menu.FindAll("a[href='admin']"));
    }

    [Fact]
    public void Administrador_VeLinkDoPainel_EmVezDeLogin()
    {
        // Arrange: usuário logado com o papel Admin
        var auth = AddAuthorization();
        auth.SetAuthorized("admin@exemplo.com");
        auth.SetRoles(AppRoles.Admin);

        // Act
        var menu = Render<PublicNavMenu>();

        // Assert
        Assert.Equal("Painel", menu.Find("a[href='admin']").TextContent);
        Assert.Empty(menu.FindAll("a[href='Account/Login']"));
    }

    [Fact]
    public void UsuarioLogadoSemPapelAdmin_NaoVeLinkDoPainel()
    {
        var auth = AddAuthorization();
        auth.SetAuthorized("cliente@exemplo.com");

        var menu = Render<PublicNavMenu>();

        Assert.Empty(menu.FindAll("a[href='admin']"));
    }

    [Fact]
    public void Menu_TemOsLinksDasSecoesDaHomeEmOrdem()
    {
        AddAuthorization();

        var menu = Render<PublicNavMenu>();

        var secoes = menu.FindAll("nav.menu a:not(.menu-acesso)")
            .Select(link => (link.GetAttribute("href"), link.TextContent));
        Assert.Equal(
            [("#servicos", "Serviços"), ("#parceiros", "Parceiros"), ("#perguntas", "Perguntas")],
            secoes);
    }

    [Fact]
    public void BotaoDeDestaque_LevaAoFormularioDeSimulacao()
    {
        AddAuthorization();

        var menu = Render<PublicNavMenu>();

        var botao = menu.Find("a.botao--topo");
        Assert.Equal("#contato", botao.GetAttribute("href"));
        Assert.Equal("Simular grátis", botao.TextContent);
    }

    [Fact]
    public void BotaoDoMenuCelular_ComecaFechadoEApontaParaOMenu()
    {
        AddAuthorization();

        var menu = Render<PublicNavMenu>();

        var botao = menu.Find("button.menu-botao");
        Assert.Equal("false", botao.GetAttribute("aria-expanded"));
        Assert.Equal("menu", botao.GetAttribute("aria-controls"));
        Assert.NotNull(menu.Find("nav#menu"));
    }
}
