using System.Text.RegularExpressions;

namespace GoldenJM.Tests.Tema;

// Guarda da PALETA: toda cor do app vem de wwwroot/css/tema.css.
// Se alguém escrever uma cor fixa (ex.: "color: #1b6ec2" ou "background: white")
// em qualquer outro CSS do projeto, este teste falha e aponta arquivo e linha.
// Imagens embutidas (url(...)) e o Bootstrap original (wwwroot/lib) ficam de fora.
public partial class TemaCoresTests
{
    private static readonly string RaizDaSolucao = AcharRaiz();

    private static string AcharRaiz()
    {
        var pasta = new DirectoryInfo(AppContext.BaseDirectory);
        while (pasta is not null && !File.Exists(Path.Combine(pasta.FullName, "GoldenJM.slnx")))
        {
            pasta = pasta.Parent;
        }

        return pasta?.FullName ?? throw new InvalidOperationException("GoldenJM.slnx não encontrado.");
    }

    /// <summary>CSS escritos para o projeto (exceto o próprio tema e bibliotecas de terceiros).</summary>
    private static IEnumerable<string> ArquivosCss()
    {
        var projetos = new[] { "GoldenJM/GoldenJM", "GoldenJM/GoldenJM.Client" }
            .Select(caminho => Path.Combine(RaizDaSolucao, caminho));

        return projetos
            .SelectMany(projeto => Directory.EnumerateFiles(projeto, "*.css", SearchOption.AllDirectories))
            .Where(arquivo =>
            {
                var relativo = Path.GetRelativePath(RaizDaSolucao, arquivo).Replace('\\', '/');
                return !relativo.Contains("/bin/") && !relativo.Contains("/obj/")
                    && !relativo.Contains("/wwwroot/lib/")
                    && !relativo.EndsWith("/wwwroot/css/tema.css");
            });
    }

    // Valor de uma declaração CSS: o que vem depois de "propriedade:" até ";" ou "}".
    [GeneratedRegex(@"[\w-]+\s*:\s*(?<valor>[^;{}]+)")]
    private static partial Regex Declaracao();

    [GeneratedRegex(@"url\([^)]*\)", RegexOptions.IgnoreCase)]
    private static partial Regex UrlEmbutida();

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b|\b(white|black|red|blue|green|yellow|lightyellow|gray|grey|orange|purple|navy|silver)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CorFixa();

    [Fact]
    public void ArquivosDeEstilo_ForamEncontrados()
    {
        // Garante que o teste abaixo está realmente olhando os arquivos (e não passando "no vazio").
        var nomes = ArquivosCss().Select(Path.GetFileName).ToList();
        Assert.Contains("app.css", nomes);
        Assert.Contains("publico.css", nomes);
        Assert.Contains("bootstrap-tema.css", nomes);
        Assert.Contains("NavMenu.razor.css", nomes);
        Assert.Contains("Abertura.razor.css", nomes);
    }

    [Fact]
    public void NenhumCss_UsaCorFixaForaDoTema()
    {
        var violacoes = new List<string>();

        foreach (var arquivo in ArquivosCss())
        {
            var linhas = File.ReadAllLines(arquivo);
            for (var i = 0; i < linhas.Length; i++)
            {
                var semImagens = UrlEmbutida().Replace(linhas[i], "");
                foreach (Match declaracao in Declaracao().Matches(semImagens))
                {
                    var cor = CorFixa().Match(declaracao.Groups["valor"].Value);
                    if (cor.Success)
                    {
                        violacoes.Add($"{Path.GetRelativePath(RaizDaSolucao, arquivo)}:{i + 1} usa \"{cor.Value}\"");
                    }
                }
            }
        }

        Assert.True(violacoes.Count == 0,
            "Use as variáveis de wwwroot/css/tema.css em vez de cores fixas:\n" + string.Join("\n", violacoes));
    }

    [Fact]
    public void Tema_TodasAsVariaveisFicamDentroDoRoot()
    {
        // Uma variável escrita fora do bloco ":root { ... }" é ignorada pelo navegador
        // (e as telas perdem a cor sem nenhum aviso).
        var tema = File.ReadAllText(Path.Combine(RaizDaSolucao, "GoldenJM/GoldenJM/wwwroot/css/tema.css"));
        var inicio = tema.IndexOf(":root {", StringComparison.Ordinal);
        var fim = tema.IndexOf('}', inicio);

        Assert.True(inicio >= 0, "Bloco :root não encontrado em tema.css.");
        var depoisDoRoot = tema[(fim + 1)..];
        Assert.DoesNotMatch(new Regex(@"^\s*--[\w-]+\s*:", RegexOptions.Multiline), depoisDoRoot);
    }

    [Theory]
    [InlineData("--fundo", "#f6f3ea")]
    [InlineData("--texto", "#373435")]
    [InlineData("--acento", "#f9c426")]
    [InlineData("--filme", "#e2c256")]
    public void Tema_MantemAsCoresDaMarca(string variavel, string cor)
    {
        // As cores-base da marca Golden (mesmas do site cinematográfico original).
        var tema = File.ReadAllText(Path.Combine(RaizDaSolucao, "GoldenJM/GoldenJM/wwwroot/css/tema.css"));
        Assert.Matches($@"{Regex.Escape(variavel)}:\s*{Regex.Escape(cor)};", tema);
    }
}
