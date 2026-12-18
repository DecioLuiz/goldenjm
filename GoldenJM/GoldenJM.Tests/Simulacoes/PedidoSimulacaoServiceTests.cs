using GoldenJM.Data;
using GoldenJM.Notificacoes;
using GoldenJM.Simulacoes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace GoldenJM.Tests.Simulacoes;

// FakeTimeProvider é um "relógio de mentira": o teste decide que horas são,
// então as datas salvas são previsíveis (sem depender do relógio do computador).
public class PedidoSimulacaoServiceTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 16, 15, 30, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider relogio = new(Agora);
    private readonly ApplicationDbContext db = new(
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // banco novo e vazio para cada teste
            .Options);

    private PedidoSimulacaoService CriarServico() => new(db, relogio, new NotificacaoService(db, relogio));

    private static PedidoSimulacaoForm Form(string nome = "Maria") => new()
    {
        Nome = nome,
        Telefone = "(31) 99986-3477",
        Servico = "Seguro",
    };

    [Fact]
    public async Task Registrar_SalvaComDadosNormalizadosEHorarioAtual()
    {
        var form = new PedidoSimulacaoForm
        {
            Nome = "  Maria Souza  ",
            Telefone = "+55 (31) 99986-3477",
            Servico = "Seguro",
            Email = "  maria@exemplo.com ",
            Mensagem = "  Seguro do carro  ",
        };

        await CriarServico().RegistrarAsync(form);

        var salvo = Assert.Single(db.PedidosSimulacao);
        Assert.Equal("Maria Souza", salvo.Nome);
        Assert.Equal("31999863477", salvo.Telefone);
        Assert.Equal("Seguro", salvo.Servico);
        Assert.Equal("maria@exemplo.com", salvo.Email);
        Assert.Equal("Seguro do carro", salvo.Mensagem);
        Assert.Equal(Agora, salvo.CriadoEm);
    }

    [Fact]
    public async Task Registrar_CamposOpcionaisEmBranco_SalvaComoNulo()
    {
        var form = Form();
        form.Email = "   ";
        form.Mensagem = "";

        await CriarServico().RegistrarAsync(form);

        var salvo = Assert.Single(db.PedidosSimulacao);
        Assert.Null(salvo.Email);
        Assert.Null(salvo.Mensagem);
    }

    [Fact]
    public async Task Registrar_TelefoneInvalido_LancaExcecaoENaoSalva()
    {
        var form = Form();
        form.Telefone = "123";

        await Assert.ThrowsAsync<ArgumentException>(() => CriarServico().RegistrarAsync(form));
        Assert.Empty(db.PedidosSimulacao);
    }

    [Fact]
    public async Task MarcarRespondido_MarcaEDesmarca()
    {
        var servico = CriarServico();
        var pedido = await servico.RegistrarAsync(Form());
        Assert.False(pedido.Respondido);

        await servico.MarcarRespondidoAsync(pedido.Id, true);
        Assert.True(Assert.Single((await servico.ListarAsync()).Itens).Respondido);

        await servico.MarcarRespondidoAsync(pedido.Id, false);
        Assert.False(Assert.Single((await servico.ListarAsync()).Itens).Respondido);
    }

    [Fact]
    public async Task Listar_OrdenaDoMaisNovoParaOMaisAntigo()
    {
        var servico = CriarServico();
        await servico.RegistrarAsync(Form("Primeiro"));
        relogio.Advance(TimeSpan.FromMinutes(5));
        await servico.RegistrarAsync(Form("Segundo"));
        relogio.Advance(TimeSpan.FromMinutes(5));
        await servico.RegistrarAsync(Form("Terceiro"));

        var pagina = await servico.ListarAsync();

        Assert.Equal(["Terceiro", "Segundo", "Primeiro"], pagina.Itens.Select(p => p.Nome));
    }

    [Fact]
    public async Task Listar_UltimaPagina_TrazOQueSobra()
    {
        var servico = CriarServico();
        for (var i = 1; i <= 5; i++)
        {
            await servico.RegistrarAsync(Form($"Pedido {i}"));
            relogio.Advance(TimeSpan.FromMinutes(1));
        }

        var pagina = await servico.ListarAsync(pagina: 3, tamanhoPagina: 2);

        Assert.Equal(["Pedido 1"], pagina.Itens.Select(p => p.Nome));
        Assert.Equal(5, pagina.Total);
        Assert.Equal(3, pagina.TotalPaginas);
        Assert.True(pagina.TemAnterior);
        Assert.False(pagina.TemProxima);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Listar_PaginaMenorQueUm_UsaAPrimeira(int paginaPedida)
    {
        var servico = CriarServico();
        await servico.RegistrarAsync(Form());

        var pagina = await servico.ListarAsync(pagina: paginaPedida);

        Assert.Equal(1, pagina.Pagina);
        Assert.Single(pagina.Itens);
        Assert.False(pagina.TemAnterior);
    }

    [Fact]
    public async Task Listar_SemPedidos_TemUmaPaginaVazia()
    {
        var pagina = await CriarServico().ListarAsync();

        Assert.Empty(pagina.Itens);
        Assert.Equal(0, pagina.Total);
        Assert.Equal(1, pagina.TotalPaginas);
        Assert.False(pagina.TemProxima);
    }
}
