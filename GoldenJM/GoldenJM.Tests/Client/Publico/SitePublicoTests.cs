using GoldenJM.Client.Publico;

namespace GoldenJM.Tests.Client.Publico;

public class SitePublicoTests
{
    [Fact]
    public void WhatsAppLink_SemMensagem_UsaAMensagemPadrao()
    {
        Assert.Equal(
            "https://wa.me/5531999863477?text=Ol%C3%A1%2C%20quero%20fazer%20uma%20simula%C3%A7%C3%A3o.",
            SitePublico.WhatsAppLink());
    }

    [Fact]
    public void WhatsAppLink_ComMensagem_CodificaOTexto()
    {
        // "&" e "=" codificados: o texto não consegue "inventar" outros parâmetros no link.
        Assert.Equal("https://wa.me/5531999863477?text=a%26b%3Dc", SitePublico.WhatsAppLink("a&b=c"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void WhatsAppLink_MensagemEmBranco_UsaAMensagemPadrao(string mensagem)
    {
        Assert.Equal(SitePublico.WhatsAppLink(), SitePublico.WhatsAppLink(mensagem));
    }
}
