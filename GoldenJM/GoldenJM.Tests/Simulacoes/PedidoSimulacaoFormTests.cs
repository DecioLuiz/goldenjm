using System.ComponentModel.DataAnnotations;
using GoldenJM.Simulacoes;

namespace GoldenJM.Tests.Simulacoes;

// Validator.TryValidateObject roda as mesmas regras ([Required], [StringLength],
// [TelefoneBrasil] e Validate) que o Blazor roda quando o formulário é enviado.
public class PedidoSimulacaoFormTests
{
    private static PedidoSimulacaoForm FormularioValido() => new()
    {
        Nome = "Maria Souza",
        Telefone = "(31) 99986-3477",
        Servico = "Antecipação do FGTS",
        Email = "maria@exemplo.com",
        Mensagem = "Quero antecipar o saque-aniversário.",
    };

    /// <summary>Valida e devolve os nomes dos campos que tiveram erro.</summary>
    private static List<string> CamposComErro(PedidoSimulacaoForm form)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), erros, validateAllProperties: true);
        return erros.SelectMany(erro => erro.MemberNames).ToList();
    }

    [Fact]
    public void FormularioCompleto_EValido()
    {
        Assert.Empty(CamposComErro(FormularioValido()));
    }

    [Fact]
    public void SoCamposObrigatorios_EValido()
    {
        var form = FormularioValido();
        form.Email = null;
        form.Mensagem = null;

        Assert.Empty(CamposComErro(form));
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")] // 1 caractere: abaixo do mínimo (2)
    public void NomeVazioOuCurto_DaErroNoNome(string nome)
    {
        var form = FormularioValido();
        form.Nome = nome;

        Assert.Equal([nameof(PedidoSimulacaoForm.Nome)], CamposComErro(form));
    }

    [Fact]
    public void NomeNoLimiteMaximo_EValido()
    {
        var form = FormularioValido();
        form.Nome = new string('a', PedidoSimulacaoForm.NomeMaximo);

        Assert.Empty(CamposComErro(form));
    }

    [Fact]
    public void NomeAcimaDoLimite_DaErroNoNome()
    {
        var form = FormularioValido();
        form.Nome = new string('a', PedidoSimulacaoForm.NomeMaximo + 1);

        Assert.Equal([nameof(PedidoSimulacaoForm.Nome)], CamposComErro(form));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    public void TelefoneVazioOuInvalido_DaErroNoTelefone(string telefone)
    {
        var form = FormularioValido();
        form.Telefone = telefone;

        Assert.Equal([nameof(PedidoSimulacaoForm.Telefone)], CamposComErro(form));
    }

    [Fact]
    public void ServicoForaDaLista_DaErroNoServico()
    {
        var form = FormularioValido();
        form.Servico = "Serviço inventado";

        Assert.Equal([nameof(PedidoSimulacaoForm.Servico)], CamposComErro(form));
    }

    [Fact]
    public void TodosOsServicosDaLista_SaoAceitos()
    {
        foreach (var servico in PedidoSimulacaoForm.ServicosPermitidos)
        {
            var form = FormularioValido();
            form.Servico = servico;
            Assert.Empty(CamposComErro(form));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EmailEmBranco_EValido_PorqueEOpcional(string? email)
    {
        var form = FormularioValido();
        form.Email = email;

        Assert.Empty(CamposComErro(form));
    }

    [Fact]
    public void EmailMalFormado_DaErroNoEmail()
    {
        var form = FormularioValido();
        form.Email = "maria.exemplo.com";

        Assert.Equal([nameof(PedidoSimulacaoForm.Email)], CamposComErro(form));
    }

    [Fact]
    public void MensagemNoLimite_EValida()
    {
        var form = FormularioValido();
        form.Mensagem = new string('x', PedidoSimulacaoForm.MensagemMaximo);

        Assert.Empty(CamposComErro(form));
    }

    [Fact]
    public void MensagemAcimaDoLimite_DaErroNaMensagem()
    {
        var form = FormularioValido();
        form.Mensagem = new string('x', PedidoSimulacaoForm.MensagemMaximo + 1);

        Assert.Equal([nameof(PedidoSimulacaoForm.Mensagem)], CamposComErro(form));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("https://spam.exemplo", true)]
    public void PareceRobo_SoQuandoOCampoEscondidoVemPreenchido(string? site, bool esperado)
    {
        var form = FormularioValido();
        form.Site = site;

        Assert.Equal(esperado, form.PareceRobo);
    }
}
