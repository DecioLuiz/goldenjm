using GoldenJM.Components;
using GoldenJM.Components.Account;
using GoldenJM.Components.Pages.Admin;
using GoldenJM.Data;
using GoldenJM.Notificacoes;
using GoldenJM.Simulacoes;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddInteractiveWebAssemblyComponents()
    .AddAuthenticationStateSerialization();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

// A connection string NÃO fica no appsettings.json (contém senha).
// Desenvolvimento: User Secrets (dotnet user-secrets). Produção: variável de ambiente
// ConnectionStrings__DefaultConnection ou um cofre de segredos.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' não configurada. Em desenvolvimento, defina-a com " +
        "'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\" --project GoldenJM/GoldenJM'.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddRoles<IdentityRole>() // habilita papéis (ex.: Admin) e os inclui no login do usuário
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddErrorDescriber<IdentityErrorDescriberPtBr>() // mensagens de erro do Identity em português
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

// Pedidos de simulação (formulário da home).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PedidoSimulacaoService>();
builder.Services.AddScoped<NotificacaoService>();

// Limite de envios do formulário público por IP, contra spam e robôs.
// Vale só para POST na home (o formulário); visitas normais (GET) não são limitadas.
// ATENÇÃO na publicação: atrás de proxy/balanceador, configure ForwardedHeaders
// para que RemoteIpAddress seja o IP real do visitante.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Muitos envios em pouco tempo. Aguarde alguns minutos ou chame a Golden no WhatsApp.", cancellationToken);
    };
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        HttpMethods.IsPost(http.Request.Method) && http.Request.Path == "/"
            ? RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) })
            : RateLimitPartition.GetNoLimiter("sem-limite"));
});

var app = builder.Build();

// Garante o papel Admin e o atribui ao e-mail de "Seed:AdminEmail", se configurado.
await IdentitySeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(GoldenJM.Client._Imports).Assembly);

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

// Ações dos formulários do painel (marcar como respondido / como lida).
app.MapAdminEndpoints();

app.Run();
