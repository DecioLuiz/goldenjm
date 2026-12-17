using Bunit;
using GoldenJM.Client.Layout;
using GoldenJM.Client.Publico;

namespace GoldenJM.Tests.Client.Layout;

public class PublicFooterTests : BunitContext
{
    [Fact]
    public void Rodape_MostraEnderecoEHorario()
    {
        var rodape = Render<PublicFooter>();

        var textos = rodape.FindAll(".rodape-grade p").Select(p => p.TextContent.Trim()).ToList();
        Assert.Contains(SitePublico.EnderecoLinha1, textos);
        Assert.Contains(SitePublico.EnderecoLinha2, textos);
        Assert.Contains($"CEP {SitePublico.Cep}", textos);
        Assert.Contains(SitePublico.Horario, textos);
    }

    [Fact]
    public void LinkDoWhatsApp_AbreEmNovaAbaComSeguranca()
    {
        var rodape = Render<PublicFooter>();

        var link = rodape.Find($"a[href='{SitePublico.WhatsAppLink()}']");
        Assert.Equal("_blank", link.GetAttribute("target"));
        // rel="noopener": a página aberta não consegue controlar a aba do nosso site.
        Assert.Equal("noopener", link.GetAttribute("rel"));
    }

    [Fact]
    public void LinksExternos_TodosUsamNoopener()
    {
        var rodape = Render<PublicFooter>();

        var externos = rodape.FindAll("a[target='_blank']");
        Assert.Equal(3, externos.Count); // Como chegar, WhatsApp, Instagram
        Assert.All(externos, link => Assert.Equal("noopener", link.GetAttribute("rel")));
    }
}
