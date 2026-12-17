using System.ComponentModel.DataAnnotations;

namespace GoldenJM.Simulacoes;

/// <summary>
/// Validação de formulário: o campo precisa ser um telefone brasileiro com DDD.
/// Campo vazio é aceito aqui; para torná-lo obrigatório, use também [Required].
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class TelefoneBrasilAttribute : ValidationAttribute
{
    public TelefoneBrasilAttribute()
        : base("Informe um telefone com DDD, por exemplo (31) 99999-9999.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null
        || (value is string texto && (string.IsNullOrWhiteSpace(texto) || TelefoneBrasil.Normalizar(texto) is not null));
}
