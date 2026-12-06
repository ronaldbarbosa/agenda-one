using AgendaOne.Application.Features.Usuarios.Commands.AtualizarUsuario;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RegraNegocio", "RN-USU-01")]
[Trait("RegraNegocio", "RN-USU-02")]
public sealed class AtualizarUsuarioCommandValidatorTests
{
    private readonly AtualizarUsuarioCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(
            new AtualizarUsuarioCommand("Usuário", "usuario@teste.com"));

        Assert.True(resultado.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Deve_rejeitar_nome_vazio(string nome)
    {
        var resultado = _validator.Validate(
            new AtualizarUsuarioCommand(nome, "usuario@teste.com"));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarUsuarioCommand.Nome));
    }

    [Theory]
    [InlineData("")]
    [InlineData("email-invalido")]
    public void Deve_rejeitar_email_invalido(string email)
    {
        var resultado = _validator.Validate(
            new AtualizarUsuarioCommand("Usuário", email));

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(AtualizarUsuarioCommand.Email));
    }
}
