using AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF01")]
public sealed class CriarAtividadeCommandValidatorTests
{
    private readonly CriarAtividadeCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(CriarCommand());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_agenda_vazia()
    {
        var resultado = _validator.Validate(CriarCommand() with { AgendaId = Guid.Empty });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAtividadeCommand.AgendaId));
    }

    [Fact]
    public void Deve_rejeitar_titulo_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Titulo = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAtividadeCommand.Titulo));
    }

    [Fact]
    public void Deve_rejeitar_data_fim_menor_que_inicio()
    {
        var inicio = DateTime.UtcNow.AddHours(1);
        var resultado = _validator.Validate(CriarCommand() with
        {
            DataInicio = inicio,
            DataFim = inicio.AddMinutes(-30)
        });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarAtividadeCommand.DataFim));
    }

    [Fact]
    public void Deve_rejeitar_antecedencia_negativa()
    {
        var resultado = _validator.Validate(CriarCommand() with { AntecedenciaNotificacaoMinutos = -1 });

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CriarAtividadeCommand.AntecedenciaNotificacaoMinutos));
    }

    private static CriarAtividadeCommand CriarCommand() =>
        new(
            Guid.NewGuid(),
            "Reunião",
            null,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(2),
            false,
            null);
}
