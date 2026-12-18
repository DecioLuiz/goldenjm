using System.Security.Claims;
using GoldenJM.Client.Security;
using GoldenJM.Notificacoes;
using GoldenJM.Simulacoes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GoldenJM.Components.Pages.Admin;

/// <summary>
/// Ações dos formulários do painel. Todas exigem o papel Admin, e receber os dados com
/// [FromForm] faz o ASP.NET Core exigir o token antiforgery (proteção contra CSRF).
/// </summary>
public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/admin")
            .RequireAuthorization(new AuthorizeAttribute { Roles = AppRoles.Admin });

        // Checkbox desmarcado não é enviado pelo navegador: por isso o padrão é false.
        admin.MapPost("/simulacoes/respondido", async (
            PedidoSimulacaoService pedidos, [FromForm] int id, [FromForm] int pagina, [FromForm] bool respondido = false) =>
        {
            await pedidos.MarcarRespondidoAsync(id, respondido);
            return TypedResults.LocalRedirect($"~/admin/simulacoes?pagina={pagina}");
        });

        admin.MapPost("/notificacoes/lida", async (
            NotificacaoService notificacoes, ClaimsPrincipal usuario, [FromForm] int id) =>
        {
            await notificacoes.MarcarComoLidaAsync(id, usuario.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return TypedResults.LocalRedirect("~/admin/notificacoes");
        });
    }
}
