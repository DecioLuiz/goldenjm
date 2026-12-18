using GoldenJM.Data;
using GoldenJM.Notificacoes;
using Microsoft.EntityFrameworkCore;

namespace GoldenJM.Simulacoes;

/// <summary>Grava e consulta os pedidos de simulação.</summary>
public class PedidoSimulacaoService(ApplicationDbContext db, TimeProvider relogio, NotificacaoService notificacoes)
{
    public const int TamanhoPaginaPadrao = 50;

    /// <summary>
    /// Salva um pedido JÁ VALIDADO. Os textos são aparados e o telefone é
    /// guardado só com dígitos. Os administradores recebem uma notificação.
    /// </summary>
    public async Task<PedidoSimulacao> RegistrarAsync(PedidoSimulacaoForm form, CancellationToken cancellationToken = default)
    {
        var telefone = TelefoneBrasil.Normalizar(form.Telefone)
            ?? throw new ArgumentException("Telefone inválido: valide o formulário antes de registrar.", nameof(form));

        var pedido = new PedidoSimulacao
        {
            Nome = form.Nome.Trim(),
            Telefone = telefone,
            Servico = form.Servico,
            Email = VazioParaNulo(form.Email),
            Mensagem = VazioParaNulo(form.Mensagem),
            CriadoEm = relogio.GetUtcNow(),
        };

        db.PedidosSimulacao.Add(pedido);
        await notificacoes.AdicionarParaAdminsAsync($"Novo pedido de simulação de {pedido.Nome}", "admin/simulacoes", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return pedido;
    }

    /// <summary>Lista os pedidos do mais novo para o mais antigo, em páginas (a primeira é 1).</summary>
    public async Task<PaginaDePedidos> ListarAsync(int pagina = 1, int tamanhoPagina = TamanhoPaginaPadrao, CancellationToken cancellationToken = default)
    {
        pagina = Math.Max(1, pagina);
        tamanhoPagina = Math.Clamp(tamanhoPagina, 1, 200);

        var total = await db.PedidosSimulacao.CountAsync(cancellationToken);
        var itens = await db.PedidosSimulacao
            .AsNoTracking()
            .OrderByDescending(p => p.CriadoEm)
            .ThenByDescending(p => p.Id)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        return new PaginaDePedidos(itens, pagina, tamanhoPagina, total);
    }

    public async Task MarcarRespondidoAsync(int id, bool respondido)
    {
        if (await db.PedidosSimulacao.FindAsync(id) is { } pedido)
        {
            pedido.Respondido = respondido;
            await db.SaveChangesAsync();
        }
    }

    private static string? VazioParaNulo(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}

public record PaginaDePedidos(IReadOnlyList<PedidoSimulacao> Itens, int Pagina, int TamanhoPagina, int Total)
{
    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(Total / (double)TamanhoPagina));
    public bool TemAnterior => Pagina > 1;
    public bool TemProxima => Pagina < TotalPaginas;
}
