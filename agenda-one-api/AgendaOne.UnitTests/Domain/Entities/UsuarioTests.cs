using AgendaOne.Domain.Entities;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class UsuarioTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-USU-01")]
    public void Deve_lancar_quando_nome_invalido(string? nome)
    {
        var excecao = Assert.Throws<ArgumentException>(() => new Usuario(nome!, "usuario@teste.com"));

        Assert.Equal("nome", excecao.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("email-invalido")]
    [InlineData("sem-arroba.com")]
    [Trait("RegraNegocio", "RN-USU-02")]
    public void Deve_lancar_quando_email_invalido(string? email)
    {
        var excecao = Assert.Throws<ArgumentException>(() => new Usuario("Fulano", email!));

        Assert.Equal("email", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-01")]
    public void Deve_criar_usuario_com_dados_normalizados()
    {
        var usuario = new Usuario("  Fulano de Tal  ", "  usuario@teste.com  ");

        Assert.Equal("Fulano de Tal", usuario.Nome);
        Assert.Equal("usuario@teste.com", usuario.Email);
        Assert.True(usuario.Ativo);
        Assert.False(usuario.FoiExcluido);
        Assert.NotEqual(Guid.Empty, usuario.Id);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-01")]
    public void Deve_atualizar_nome_normalizado()
    {
        var usuario = new Usuario("Fulano", "usuario@teste.com");

        usuario.AtualizarNome("  Beltrano  ");

        Assert.Equal("Beltrano", usuario.Nome);
        Assert.NotNull(usuario.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-02")]
    public void Deve_atualizar_email_normalizado()
    {
        var usuario = new Usuario("Fulano", "usuario@teste.com");

        usuario.AtualizarEmail("  novo@teste.com  ");

        Assert.Equal("novo@teste.com", usuario.Email);
        Assert.NotNull(usuario.AtualizadoEm);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-USU-01")]
    public void Deve_lancar_ao_atualizar_nome_invalido(string? nome)
    {
        var usuario = new Usuario("Fulano", "usuario@teste.com");

        var excecao = Assert.Throws<ArgumentException>(() => usuario.AtualizarNome(nome!));

        Assert.Equal("nome", excecao.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("email-invalido")]
    [Trait("RegraNegocio", "RN-USU-02")]
    public void Deve_lancar_ao_atualizar_email_invalido(string? email)
    {
        var usuario = new Usuario("Fulano", "usuario@teste.com");

        var excecao = Assert.Throws<ArgumentException>(() => usuario.AtualizarEmail(email!));

        Assert.Equal("email", excecao.ParamName);
    }
}
