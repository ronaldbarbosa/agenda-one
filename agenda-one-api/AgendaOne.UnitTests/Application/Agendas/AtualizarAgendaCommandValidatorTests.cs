using AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF13")]
public sealed class AtualizarAgendaCommandValidatorTests
{
    private readonly AtualizarAgendaCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(CriarCommand());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_agenda_vazia()
    {
        var resultado = _validator.Validate(CriarCommand() with { Id = Guid.Empty });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarAgendaCommand.Id));
    }

    [Fact]
    public void Deve_rejeitar_titulo_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Titulo = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarAgendaCommand.Titulo));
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
            erro => erro.PropertyName == nameof(AtualizarAgendaCommand.DuracaoMaximaAtividade));
    }

    private static AtualizarAgendaCommand CriarCommand() =>
        new(
            Guid.NewGuid(),
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
}
