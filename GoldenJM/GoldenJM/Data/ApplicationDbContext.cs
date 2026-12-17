using GoldenJM.Simulacoes;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GoldenJM.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public DbSet<PedidoSimulacao> PedidosSimulacao => Set<PedidoSimulacao>();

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
        }
    }
}
