using Bunit;
using GoldenJM.Client.Pages.Admin;

namespace GoldenJM.Tests.Client.Pages.Admin;

// Testes do componente Counter.razor (projeto GoldenJM.Client).
//
// Herdar de BunitContext dá acesso ao método Render<T>(), que monta o
// componente em memória, sem navegador, para podermos inspecionar o HTML
// gerado e simular cliques.
//
// Cada teste segue o padrão AAA:
//   Arrange — prepara o cenário (renderiza o componente)
//   Act     — executa a ação que está sendo testada (clica no botão)
//   Assert  — verifica se o resultado é o esperado
public class CounterTests : BunitContext
{
    [Fact]
    public void Contador_IniciaEmZero()
    {
        // Arrange + Act
        var componente = Render<Counter>();

        // Assert
        var status = componente.Find("p[role='status']");
        Assert.Equal("Current count: 0", status.TextContent);
    }

    [Fact]
    public void Contador_AoClicarNoBotao_IncrementaEmUm()
    {
        // Arrange
        var componente = Render<Counter>();

        // Act
        componente.Find("button").Click();

        // Assert
        Assert.Equal("Current count: 1", componente.Find("p[role='status']").TextContent);
    }

    // [Theory] roda o mesmo teste várias vezes, uma para cada [InlineData].
    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(10)]
    public void Contador_AposVariosCliques_MostraTotalDeCliques(int cliques)
    {
        // Arrange
        var componente = Render<Counter>();
        var botao = componente.Find("button");

        // Act
        for (var i = 0; i < cliques; i++)
        {
            botao.Click();
        }

        // Assert
        Assert.Equal($"Current count: {cliques}", componente.Find("p[role='status']").TextContent);
    }
}
