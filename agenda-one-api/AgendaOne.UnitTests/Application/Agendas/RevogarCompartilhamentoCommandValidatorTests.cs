using AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF16")]
public sealed class RevogarCompartilhamentoCommandValidatorTests
{
    private readonly RevogarCompartilhamentoCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(
            new RevogarCompartilhamentoCommand(Guid.NewGuid(), "convidado@teste.com"));

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_email_invalido()
    {
        var resultado = _validator.Validate(
            new RevogarCompartilhamentoCommand(Guid.NewGuid(), "email-invalido"));

        Assert.Contains(
            resultado.Errors,
            erro => erro.PropertyName == nameof(RevogarCompartilhamentoCommand.Email));
    }
}
