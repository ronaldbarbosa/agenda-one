using AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class AlterarSenhaCommandValidatorTests
{
    private readonly AlterarSenhaCommandValidator _validator = new();

    [Fact]
    [Trait("RegraNegocio", "RN-USU-04")]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(
            new AlterarSenhaCommand("Senha@123", "NovaSenha@456"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("RegraNegocio", "RN-USU-04")]
    public void Deve_rejeitar_senha_atual_vazia(string senhaAtual)
    {
        var resultado = _validator.Validate(
            new AlterarSenhaCommand(senhaAtual, "NovaSenha@456"));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AlterarSenhaCommand.SenhaAtual));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("RegraNegocio", "RN-USU-04")]
    public void Deve_rejeitar_nova_senha_vazia(string novaSenha)
    {
        var resultado = _validator.Validate(
            new AlterarSenhaCommand("Senha@123", novaSenha));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AlterarSenhaCommand.NovaSenha));
    }
}
