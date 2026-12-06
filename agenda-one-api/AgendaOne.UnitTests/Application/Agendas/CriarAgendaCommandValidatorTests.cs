using AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF10")]
public sealed class CriarAgendaCommandValidatorTests
{
    private readonly CriarAgendaCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(CriarCommand());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_titulo_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Titulo = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAgendaCommand.Titulo));
    }

    [Fact]
    public void Deve_rejeitar_titulo_acima_do_limite()
    {
        var resultado = _validator.Validate(CriarCommand() with { Titulo = new string('a', 151) });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAgendaCommand.Titulo));
    }

    [Fact]
    public void Deve_rejeitar_descricao_acima_do_limite()
    {
        var resultado = _validator.Validate(CriarCommand() with { Descricao = new string('a', 1001) });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAgendaCommand.Descricao));
    }

    [Fact]
    public void Deve_rejeitar_duracao_minima_nao_positiva()
    {
        var resultado = _validator.Validate(CriarCommand() with
        {
            DuracaoMinimaAtividade = TimeSpan.Zero
        });

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CriarAgendaCommand.DuracaoMinimaAtividade));
    }

    [Fact]
    public void Deve_rejeitar_duracao_maxima_menor_que_minima()
    {
        var resultado = _validator.Validate(CriarCommand() with
        {
            DuracaoMinimaAtividade = TimeSpan.FromHours(2),
            DuracaoMaximaAtividade = TimeSpan.FromHours(1)
        });

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CriarAgendaCommand.DuracaoMaximaAtividade));
    }

    private static CriarAgendaCommand CriarCommand() =>
        new(
            "Trabalho",
            "Agenda profissional",
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
}
