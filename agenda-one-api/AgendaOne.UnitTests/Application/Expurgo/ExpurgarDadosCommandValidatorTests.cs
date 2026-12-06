using AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;
using Xunit;

namespace AgendaOne.UnitTests.Application.Expurgo;

[Trait("RNF", "RNF05")]
[Trait("RegraNegocio", "RN-GER-02")]
public sealed class ExpurgarDadosCommandValidatorTests
{
    private readonly ExpurgarDadosCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(new ExpurgarDadosCommand(90, 500));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_retencao_negativa()
    {
        var resultado = _validator.Validate(new ExpurgarDadosCommand(-1, 500));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(ExpurgarDadosCommand.RetencaoDias));
    }

    [Fact]
    public void Deve_rejeitar_lote_invalido()
    {
        var resultado = _validator.Validate(new ExpurgarDadosCommand(90, 0));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(ExpurgarDadosCommand.TamanhoLote));
    }
}
