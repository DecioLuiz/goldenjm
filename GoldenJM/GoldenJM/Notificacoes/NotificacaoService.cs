using GoldenJM.Client.Security;
using GoldenJM.Data;
using Microsoft.EntityFrameworkCore;

namespace GoldenJM.Notificacoes;

/// <summary>Cria, lista e marca como lidas as notificações do painel.</summary>
public class NotificacaoService(ApplicationDbContext db, TimeProvider relogio)
{
    /// <summary>
    /// Prepara uma notificação para cada administrador. NÃO salva: quem chama faz o
    /// SaveChanges junto com o próprio registro, e os dois são gravados (ou falham) juntos.
    /// </summary>
    public async Task AdicionarParaAdminsAsync(string texto, string link, CancellationToken cancellationToken = default)
    {
        var admins = await db.UserRoles
            .Join(db.Roles.Where(r => r.Name == AppRoles.Admin), ur => ur.RoleId, r => r.Id, (ur, _) => ur.UserId)
            .ToListAsync(cancellationToken);

        var agora = relogio.GetUtcNow();
        db.Notificacoes.AddRange(admins.Select(id =>
            new Notificacao { UsuarioId = id, Texto = texto, Link = link, CriadaEm = agora }));
    }

    public Task<int> ContarNaoLidasAsync(string usuarioId) =>
        db.Notificacoes.CountAsync(n => n.UsuarioId == usuarioId && !n.Lida);

    /// <summary>As 100 não lidas mais recentes; conforme são lidas, as mais antigas aparecem.</summary>
    public Task<List<Notificacao>> ListarNaoLidasAsync(string usuarioId) =>
        db.Notificacoes
            .AsNoTracking()
            .Where(n => n.UsuarioId == usuarioId && !n.Lida)
            .OrderByDescending(n => n.CriadaEm)
            .ThenByDescending(n => n.Id)
            .Take(100)
            .ToListAsync();

    /// <summary>O filtro por usuário impede que alguém altere a notificação de outra pessoa trocando o id.</summary>
    public async Task MarcarComoLidaAsync(int id, string usuarioId)
    {
        var notificacao = await db.Notificacoes.FirstOrDefaultAsync(n => n.Id == id && n.UsuarioId == usuarioId);
        if (notificacao is not null)
        {
            notificacao.Lida = true;
            await db.SaveChangesAsync();
        }
    }
}
