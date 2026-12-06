using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Usuarios.Queries.ObterPerfil;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class ObterPerfilQueryHandlerTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ObterPerfilQueryHandler _handler;

    public ObterPerfilQueryHandlerTests()
    {
        _handler = new ObterPerfilQueryHandler(
            _usuarioRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-05")]
    public async Task Deve_retornar_perfil_do_usuario_autenticado()
    {
        var usuario = new Usuario("Usuário", "usuario@teste.com");
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var resultado = await _handler.Handle(new ObterPerfilQuery(), CancellationToken.None);

        Assert.Equal(usuario.Id, resultado.Id);
        Assert.Equal(usuario.Nome, resultado.Nome);
        Assert.Equal(usuario.Email, resultado.Email);
        Assert.True(resultado.Ativo);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-05")]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new ObterPerfilQuery(), CancellationToken.None));

        _usuarioRepository.Verify(
            repositorio => repositorio.ObterPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-05")]
    public async Task Deve_lancar_quando_usuario_nao_encontrado()
    {
        var usuarioId = Guid.NewGuid();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterPerfilQuery(), CancellationToken.None));
    }
}
