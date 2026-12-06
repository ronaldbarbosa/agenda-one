using AgendaOne.Application.Features.Agendas.Commands.CompartilharAgenda;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF15")]
public sealed class CompartilharAgendaCommandValidatorTests
{
    private readonly CompartilharAgendaCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(
            new CompartilharAgendaCommand(Guid.NewGuid(), "convidado@teste.com"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("email-invalido")]
    public void Deve_rejeitar_email_invalido(string email)
    {
        var resultado = _validator.Validate(
            new CompartilharAgendaCommand(Guid.NewGuid(), email));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CompartilharAgendaCommand.Email));
    }

    [Fact]
    public void Deve_rejeitar_agenda_vazia()
    {
        var resultado = _validator.Validate(
            new CompartilharAgendaCommand(Guid.Empty, "convidado@teste.com"));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(CompartilharAgendaCommand.Id));
    }
}
