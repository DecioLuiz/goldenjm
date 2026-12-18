namespace GoldenJM.Simulacoes;

/// <summary>
/// Pedido de simulação enviado pelo formulário da home (tabela "PedidosSimulacao").
/// </summary>
public class PedidoSimulacao
{
    public int Id { get; set; }

    public required string Nome { get; set; }

    /// <summary>Somente dígitos, com DDD (ex.: 31999863477).</summary>
    public required string Telefone { get; set; }

    public required string Servico { get; set; }

    public string? Email { get; set; }

    public string? Mensagem { get; set; }

    /// <summary>Quando o pedido chegou (sempre em UTC).</summary>
    public DateTimeOffset CriadoEm { get; set; }

    /// <summary>Marcado no painel quando a equipe já respondeu o cliente.</summary>
    public bool Respondido { get; set; }
}
