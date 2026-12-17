using GoldenJM.Components.Publico;

namespace GoldenJM.Tests.Components.Publico;

// Garante que a quantidade de quadros configurada na abertura bate com os arquivos
// que existem em wwwroot. Se alguém trocar o filme e esquecer de atualizar o número,
// este teste avisa (senão a animação pararia no meio ou pediria quadros inexistentes).
public class AberturaTests
{
    private static string PastaDosQuadros(string tipo)
    {
        // Sobe a partir da pasta do teste até achar a solução, e desce até o wwwroot do servidor.
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "GoldenJM.slnx")))
        {
            pasta = pasta.Parent;
        }

        Assert.NotNull(pasta);
        return Path.Combine(pasta.FullName, "GoldenJM", "GoldenJM", "wwwroot", "publico", "frames", tipo);
    }

    [Theory]
    [InlineData("desktop")]
    [InlineData("mobile")]
    public void TotalDeQuadros_BateComOsArquivos(string tipo)
    {
        var esperados = Enumerable.Range(1, Abertura.TotalQuadros).Select(n => $"f_{n:D4}.webp");
        var existentes = Directory.GetFiles(PastaDosQuadros(tipo), "*.webp").Select(Path.GetFileName).Order();

        Assert.Equal(esperados, existentes);
    }
}
