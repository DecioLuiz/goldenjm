using GoldenJM.Notificacoes;
using GoldenJM.Simulacoes;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GoldenJM.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<PedidoSimulacao> PedidosSimulacao => Set<PedidoSimulacao>();
        public DbSet<Notificacao> Notificacoes => Set<Notificacao>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // tabelas do Identity

            builder.Entity<PedidoSimulacao>(pedido =>
            {
                pedido.ToTable("PedidosSimulacao");
                // Limites no banco iguais aos do formulário: uma segunda barreira contra dados gigantes.
                pedido.Property(p => p.Nome).HasMaxLength(PedidoSimulacaoForm.NomeMaximo);
                pedido.Property(p => p.Telefone).HasMaxLength(11);
                pedido.Property(p => p.Servico).HasMaxLength(80);
                pedido.Property(p => p.Email).HasMaxLength(PedidoSimulacaoForm.EmailMaximo);
                pedido.Property(p => p.Mensagem).HasMaxLength(PedidoSimulacaoForm.MensagemMaximo);
                pedido.HasIndex(p => p.CriadoEm); // a listagem do painel ordena por data
            });

            builder.Entity<Notificacao>(notificacao =>
            {
                notificacao.Property(n => n.Texto).HasMaxLength(Notificacao.TextoMaximo);
                notificacao.Property(n => n.Link).HasMaxLength(200);
                // Excluir o usuário exclui as notificações dele.
                notificacao.HasOne<ApplicationUser>().WithMany().HasForeignKey(n => n.UsuarioId).OnDelete(DeleteBehavior.Cascade);
                notificacao.HasIndex(n => new { n.UsuarioId, n.Lida }); // o contador do menu roda em toda página do painel
            });
        }
    }
}
