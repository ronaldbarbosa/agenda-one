using AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RF", "RF07")]
public sealed class CriarUsuarioCommandValidatorTests
{
    private readonly CriarUsuarioCommandValidator _validator = new();

    [Fact]
    public void Deve_aceitar_comando_valido()
    {
        var resultado = _validator.Validate(CriarCommand());

        Assert.True(resultado.IsValid);
    }

    [Fact]
    public void Deve_rejeitar_nome_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Nome = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Nome));
    }

    [Fact]
    public void Deve_rejeitar_nome_acima_do_limite()
    {
        var resultado = _validator.Validate(CriarCommand() with { Nome = new string('a', 151) });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Nome));
    }

    [Fact]
    public void Deve_rejeitar_email_vazio()
    {
        var resultado = _validator.Validate(CriarCommand() with { Email = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Email));
    }

    [Fact]
    public void Deve_rejeitar_email_invalido()
    {
        var resultado = _validator.Validate(CriarCommand() with { Email = "invalido" });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Email));
    }

    [Fact]
    public void Deve_rejeitar_email_acima_do_limite()
    {
        var email = $"{new string('a', 250)}@teste.com";

        var resultado = _validator.Validate(CriarCommand() with { Email = email });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Email));
    }

    [Fact]
    public void Deve_rejeitar_senha_vazia()
    {
        var resultado = _validator.Validate(CriarCommand() with { Senha = " " });

        Assert.Contains(resultado.Errors, erro => erro.PropertyName == nameof(CriarUsuarioCommand.Senha));
    }

    private static CriarUsuarioCommand CriarCommand() =>
        new("Maria", "maria@teste.com", "SenhaForte1!");
}
