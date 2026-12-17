namespace GoldenJM.Client.Publico;

/// <summary>
/// Dados públicos do negócio usados no site (topo, rodapé, botões de WhatsApp).
/// São informações que já aparecem para qualquer visitante: nada aqui é segredo.
/// </summary>
public static class SitePublico
{
    public const string Nome = "Golden Soluções Financeiras";

    /// <summary>Somente dígitos: 55 + DDD + número.</summary>
    public const string WhatsAppNumero = "5531999863477";
    public const string WhatsAppExibicao = "(31) 99986-3477";
    public const string MensagemPadrao = "Olá, quero fazer uma simulação.";

    public const string EnderecoLinha1 = "Av. Getúlio Vargas, 6005, Loja 02";
    public const string EnderecoLinha2 = "Santa Bárbara, João Monlevade, MG";
    public const string Cep = "35930-004";
    public const string Horario = "Segunda a sexta, das 9h às 18h";

    public const string ComoChegarUrl = "https://maps.app.goo.gl/qYz5SqoYPrpzJPew7";
    public const string InstagramUrl = "https://www.instagram.com/goldenjm.servicos";

    /// <summary>
    /// Link do WhatsApp da Golden com a mensagem já escrita.
    /// Sem mensagem, usa <see cref="MensagemPadrao"/>.
    /// </summary>
    public static string WhatsAppLink(string? mensagem = null)
    {
        var texto = string.IsNullOrWhiteSpace(mensagem) ? MensagemPadrao : mensagem;
        return $"https://wa.me/{WhatsAppNumero}?text={Uri.EscapeDataString(texto)}";
    }
}
