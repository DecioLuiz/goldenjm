namespace GoldenJM.Simulacoes;

/// <summary>
/// Regras para telefones brasileiros digitados pelo visitante, como
/// "(31) 99986-3477", "31 999863477" ou "+55 31 99986-3477".
/// </summary>
public static class TelefoneBrasil
{
    /// <summary>
    /// Deixa só os dígitos e remove o código do país (55), se houver.
    /// Retorna null se o resultado não for DDD + número (10 ou 11 dígitos).
    /// </summary>
    public static string? Normalizar(string? telefone)
    {
        if (string.IsNullOrWhiteSpace(telefone))
        {
            return null;
        }

        var digitos = new string(telefone.Where(char.IsAsciiDigit).ToArray());

        if (digitos.Length is 12 or 13 && digitos.StartsWith("55"))
        {
            digitos = digitos[2..];
        }

        // DDD não começa com 0 (ex.: 031 é inválido aqui).
        return digitos.Length is 10 or 11 && digitos[0] != '0' ? digitos : null;
    }

    /// <summary>
    /// Formata para exibição: "(31) 99986-3477" ou "(31) 3333-4444".
    /// Se o telefone for inválido, devolve o texto original.
    /// </summary>
    public static string Formatar(string? telefone)
    {
        var d = Normalizar(telefone);
        if (d is null)
        {
            return telefone ?? "";
        }

        var assinante = d[2..];
        var corte = assinante.Length - 4;
        return $"({d[..2]}) {assinante[..corte]}-{assinante[corte..]}";
    }

    /// <summary>Link para abrir uma conversa no WhatsApp com esse telefone (ou null se inválido).</summary>
    public static string? LinkWhatsApp(string? telefone)
    {
        var digitos = Normalizar(telefone);
        return digitos is null ? null : $"https://wa.me/55{digitos}";
    }
}
