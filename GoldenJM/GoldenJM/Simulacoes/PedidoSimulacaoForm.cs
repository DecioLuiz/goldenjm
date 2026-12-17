using System.ComponentModel.DataAnnotations;

namespace GoldenJM.Simulacoes;

/// <summary>
/// Dados digitados no formulário "Peça sua simulação grátis".
/// As regras de validação ficam aqui e são conferidas NO SERVIDOR: o que vem do
/// navegador nunca é confiável, mesmo com validação no HTML.
/// </summary>
public class PedidoSimulacaoForm : IValidatableObject
{
    public const int NomeMaximo = 100;
    public const int EmailMaximo = 254;
    public const int MensagemMaximo = 1000;

    /// <summary>Opções do campo "Serviço". Qualquer outro valor é recusado.</summary>
    public static readonly IReadOnlyList<string> ServicosPermitidos =
    [
        "Empréstimo consignado",
        "Antecipação do FGTS",
        "Financiamento ou refinanciamento de veículo",
        "Seguro",
        "Consórcio de veículo",
        "Consórcio imobiliário",
        "Renegociação de dívidas",
        "Ainda não sei",
    ];

    [Required(ErrorMessage = "Informe seu nome.")]
    [StringLength(NomeMaximo, MinimumLength = 2, ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    public string Nome { get; set; } = "";

    [Required(ErrorMessage = "Informe seu WhatsApp.")]
    [TelefoneBrasil]
    public string Telefone { get; set; } = "";

    [Required(ErrorMessage = "Escolha um serviço.")]
    public string Servico { get; set; } = ServicosPermitidos[0];

    /// <summary>Opcional: o formato só é conferido se vier preenchido (veja Validate).</summary>
    [StringLength(EmailMaximo, ErrorMessage = "O e-mail é longo demais.")]
    public string? Email { get; set; }

    [StringLength(MensagemMaximo, ErrorMessage = "A mensagem deve ter no máximo {1} caracteres.")]
    public string? Mensagem { get; set; }

    /// <summary>
    /// "Pote de mel" anti-robô: campo escondido que pessoas não veem nem preenchem.
    /// Se vier preenchido, o envio é de um robô.
    /// </summary>
    public string? Site { get; set; }

    public bool PareceRobo => !string.IsNullOrEmpty(Site);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ServicosPermitidos.Contains(Servico))
        {
            yield return new ValidationResult("Escolha um serviço da lista.", [nameof(Servico)]);
        }

        // [EmailAddress] recusaria o campo vazio; como o e-mail é opcional, só validamos se preenchido.
        if (!string.IsNullOrWhiteSpace(Email) && !new EmailAddressAttribute().IsValid(Email.Trim()))
        {
            yield return new ValidationResult("Confira o e-mail.", [nameof(Email)]);
        }
    }
}
