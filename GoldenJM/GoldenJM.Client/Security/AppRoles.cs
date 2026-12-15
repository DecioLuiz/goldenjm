namespace GoldenJM.Client.Security;

/// <summary>
/// Nomes dos papéis (roles) de usuário. Use sempre estas constantes em vez de
/// escrever o texto direto, para evitar erros de digitação em regras de acesso.
/// </summary>
public static class AppRoles
{
    /// <summary>Acesso completo ao painel administrativo (/admin).</summary>
    public const string Admin = "Admin";
}
