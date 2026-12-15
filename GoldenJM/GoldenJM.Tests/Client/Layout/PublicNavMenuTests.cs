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
        var login = menu.Find("a[href='Account/Login']");
        Assert.Equal("Login", login.TextContent);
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
        // Arrange: logado, mas sem papel nenhum
        var auth = AddAuthorization();
        auth.SetAuthorized("cliente@exemplo.com");

        // Act
        var menu = Render<PublicNavMenu>();

        // Assert
        Assert.Empty(menu.FindAll("a[href='admin']"));
    }

    [Fact]
    public void Menu_TemLinksDasSecoesPublicas()
    {
        AddAuthorization();

        var menu = Render<PublicNavMenu>();

        Assert.NotNull(menu.Find("a[href='#sobre']"));
        Assert.NotNull(menu.Find("a[href='#contato']"));
    }
}
