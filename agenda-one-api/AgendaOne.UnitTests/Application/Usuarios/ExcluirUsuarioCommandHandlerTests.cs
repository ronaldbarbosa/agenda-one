using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Usuarios.Commands.ExcluirUsuario;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RegraNegocio", "RN-GER-03")]
[Trait("RegraNegocio", "RN-USU-05")]
public sealed class ExcluirUsuarioCommandHandlerTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ExcluirUsuarioCommandHandler _handler;

    public ExcluirUsuarioCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new ExcluirUsuarioCommandHandler(
            _usuarioRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_excluir_logicamente_o_usuario_autenticado()
    {
        var usuario = new Usuario("Usuário", "usuario@teste.com");
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _handler.Handle(new ExcluirUsuarioCommand(), CancellationToken.None);

        Assert.True(usuario.FoiExcluido);
        Assert.NotNull(usuario.ExcluidoEm);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_quando_usuario_inativo()
    {
        var usuario = new Usuario("Usuário", "usuario@teste.com");
        usuario.Inativar();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(new ExcluirUsuarioCommand(), CancellationToken.None));

        Assert.False(usuario.FoiExcluido);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new ExcluirUsuarioCommand(), CancellationToken.None));
    }
}
