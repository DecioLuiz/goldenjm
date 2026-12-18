using GoldenJM.Client.Security;
using GoldenJM.Data;
using GoldenJM.Notificacoes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace GoldenJM.Tests.Notificacoes;

public class NotificacaoServiceTests
{
    private readonly ApplicationDbContext db = new(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly NotificacaoService servico;

    public NotificacaoServiceTests()
    {
        servico = new(db, new FakeTimeProvider());
        // Dois administradores e um usuário com outro papel.
        db.Roles.AddRange(new IdentityRole(AppRoles.Admin) { Id = "admin" }, new IdentityRole("Outro") { Id = "outro" });
        db.UserRoles.AddRange(
            new IdentityUserRole<string> { UserId = "ana", RoleId = "admin" },
            new IdentityUserRole<string> { UserId = "bia", RoleId = "admin" },
            new IdentityUserRole<string> { UserId = "caio", RoleId = "outro" });
        db.SaveChanges();
    }

    private async Task NotificarAsync()
    {
        await servico.AdicionarParaAdminsAsync("Novo pedido", "admin/simulacoes");
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Notificar_CriaUmaParaCadaAdmin_ENenhumaParaOsOutros()
    {
        await NotificarAsync();

        Assert.Equal(1, await servico.ContarNaoLidasAsync("ana"));
        Assert.Equal(1, await servico.ContarNaoLidasAsync("bia"));
        Assert.Equal(0, await servico.ContarNaoLidasAsync("caio"));
    }

    [Fact]
    public async Task MarcarComoLida_SaiDaListaSoDeQuemMarcou()
    {
        await NotificarAsync();
        var daAna = Assert.Single(await servico.ListarNaoLidasAsync("ana"));

        await servico.MarcarComoLidaAsync(daAna.Id, "ana");

        Assert.Empty(await servico.ListarNaoLidasAsync("ana"));
        Assert.Single(await servico.ListarNaoLidasAsync("bia"));
    }

    [Fact]
    public async Task MarcarComoLida_NotificacaoDeOutraPessoa_NaoFazNada()
    {
        await NotificarAsync();
        var daAna = Assert.Single(await servico.ListarNaoLidasAsync("ana"));

        await servico.MarcarComoLidaAsync(daAna.Id, "bia");

        Assert.Single(await servico.ListarNaoLidasAsync("ana"));
    }
}
