using GoldenJM.Simulacoes;

namespace GoldenJM.Tests.Simulacoes;

public class TelefoneBrasilAttributeTests
{
    private readonly TelefoneBrasilAttribute regra = new();

    [Theory]
    [InlineData("(31) 99986-3477")]
    [InlineData(null)]  // vazio é aceito: a obrigatoriedade é papel do [Required]
    [InlineData("")]
    public void IsValid_TelefoneValidoOuVazio_Aceita(string? valor)
    {
        Assert.True(regra.IsValid(valor));
    }

    [Fact]
    public void IsValid_TelefoneInvalido_Recusa()
    {
        Assert.False(regra.IsValid("123"));
    }

    [Fact]
    public void IsValid_ValorQueNaoETexto_Recusa()
    {
        Assert.False(regra.IsValid(31999863477L));
    }

    [Fact]
    public void MensagemDeErro_ExplicaOFormatoEsperado()
    {
        Assert.Equal("Informe um telefone com DDD, por exemplo (31) 99999-9999.", regra.FormatErrorMessage("Telefone"));
    }
}
