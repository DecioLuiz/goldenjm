namespace GoldenJM.Notificacoes;

/// <summary>
/// Aviso para UM usuário do painel (tabela "Notificacoes"). Um evento que interessa a
/// vários usuários gera uma linha para cada um: assim cada pessoa marca a sua como lida.
/// </summary>
public class Notificacao
{
    public const int TextoMaximo = 200;

    public int Id { get; set; }

    public required string UsuarioId { get; set; }

    public required string Texto { get; set; }

    /// <summary>Página do painel relacionada (ex.: "admin/simulacoes").</summary>
    public required string Link { get; set; }

    /// <summary>Sempre em UTC.</summary>
    public DateTimeOffset CriadaEm { get; set; }

    public bool Lida { get; set; }
}
