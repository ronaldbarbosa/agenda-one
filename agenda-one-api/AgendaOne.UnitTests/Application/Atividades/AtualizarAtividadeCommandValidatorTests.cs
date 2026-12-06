using AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF04")]
public sealed class AtualizarAtividadeCommandValidatorTests
{
    private readonly AtualizarAtividadeCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(CriarCommand());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_atividade_vazia()
    {
        var resultado = _validator.Validate(CriarCommand() with { Id = Guid.Empty });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarAtividadeCommand.Id));
    }

    [Fact]
    public void Deve_rejeitar_titulo_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Titulo = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarAtividadeCommand.Titulo));
    }

    [Fact]
    public void Deve_rejeitar_data_fim_menor_que_inicio()
    {
        var inicio = DateTime.UtcNow;
        var resultado = _validator.Validate(CriarCommand() with
        {
            DataInicio = inicio,
            DataFim = inicio.AddMinutes(-30)
        });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarAtividadeCommand.DataFim));
    }

    private static AtualizarAtividadeCommand CriarCommand() =>
        new(
            Guid.NewGuid(),
            "Reunião",
            null,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1),
            false,
            null);
}
