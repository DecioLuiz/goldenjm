using GoldenJM.Simulacoes;

namespace GoldenJM.Tests.Simulacoes;

public class TelefoneBrasilTests
{
    // [Theory] + [InlineData]: o mesmo teste com várias entradas. Cada linha = um caso.
    [Theory]
    [InlineData("(31) 99986-3477", "31999863477")]   // celular formatado
    [InlineData("31 3333-4444", "3133334444")]       // fixo (8 dígitos)
    [InlineData("+55 31 99986-3477", "31999863477")] // com código do país
    [InlineData("5531999863477", "31999863477")]     // 13 dígitos começando com 55
    [InlineData("553133334444", "3133334444")]       // 12 dígitos começando com 55
    [InlineData("55999998888", "55999998888")]       // DDD 55 (RS): 11 dígitos, NÃO remove o 55
    public void Normalizar_TelefoneValido_DevolveSoDigitosComDdd(string entrada, string esperado)
    {
        Assert.Equal(esperado, TelefoneBrasil.Normalizar(entrada));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123")]               // curto demais
    [InlineData("319998634")]         // 9 dígitos: falta um
    [InlineData("319998634770")]      // 12 dígitos sem começar com 55
    [InlineData("0319998634")]        // DDD começando com 0
    [InlineData("abc-def")]           // sem dígitos
    public void Normalizar_TelefoneInvalido_DevolveNull(string? entrada)
    {
        Assert.Null(TelefoneBrasil.Normalizar(entrada));
    }

    [Theory]
    [InlineData("31999863477", "(31) 99986-3477")]
    [InlineData("3133334444", "(31) 3333-4444")]
    [InlineData("+55 (31) 99986-3477", "(31) 99986-3477")]
    public void Formatar_TelefoneValido_FormataParaExibicao(string entrada, string esperado)
    {
        Assert.Equal(esperado, TelefoneBrasil.Formatar(entrada));
    }

    [Fact]
    public void Formatar_TelefoneInvalido_DevolveOTextoOriginal()
    {
        Assert.Equal("abc", TelefoneBrasil.Formatar("abc"));
    }

    [Fact]
    public void Formatar_Null_DevolveTextoVazio()
    {
        Assert.Equal("", TelefoneBrasil.Formatar(null));
    }

    [Fact]
    public void LinkWhatsApp_TelefoneValido_IncluiCodigoDoPais()
    {
        Assert.Equal("https://wa.me/5531999863477", TelefoneBrasil.LinkWhatsApp("(31) 99986-3477"));
    }

    [Fact]
    public void LinkWhatsApp_TelefoneInvalido_DevolveNull()
    {
        Assert.Null(TelefoneBrasil.LinkWhatsApp("123"));
    }
}
