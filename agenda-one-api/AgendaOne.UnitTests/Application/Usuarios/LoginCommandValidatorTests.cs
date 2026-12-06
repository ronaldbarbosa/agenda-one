using AgendaOne.Application.Features.Usuarios.Commands.Login;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Fact]
    [Trait("RF", "RF08")]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(
            new LoginCommand("usuario@teste.com", "Senha@123"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("", "Senha@123")]
    [InlineData("email-invalido", "Senha@123")]
    [Trait("RF", "RF08")]
    public void Deve_rejeitar_email_invalido(string email, string senha)
    {
        var resultado = _validator.Validate(new LoginCommand(email, senha));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(LoginCommand.Email));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [Trait("RF", "RF08")]
    public void Deve_rejeitar_senha_vazia(string senha)
    {
        var resultado = _validator.Validate(new LoginCommand("usuario@teste.com", senha));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(LoginCommand.Senha));
    }
}
