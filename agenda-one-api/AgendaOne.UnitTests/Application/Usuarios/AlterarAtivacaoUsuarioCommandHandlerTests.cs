using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Usuarios.Commands.AlterarAtivacaoUsuario;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RegraNegocio", "RN-GER-01")]
[Trait("RegraNegocio", "RN-USU-05")]
public sealed class AlterarAtivacaoUsuarioCommandHandlerTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly AlterarAtivacaoUsuarioCommandHandler _handler;

    public AlterarAtivacaoUsuarioCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new AlterarAtivacaoUsuarioCommandHandler(
            _usuarioRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_inativar_usuario_ativo()
    {
        var usuario = CriarUsuarioParaAtualizacao();

        var resultado = await _handler.Handle(
            new AlterarAtivacaoUsuarioCommand(false),
            CancellationToken.None);

        Assert.False(usuario.Ativo);
        Assert.False(resultado.Ativo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_reativar_usuario_inativo()
    {
        var usuario = CriarUsuarioParaAtualizacao();
        usuario.Inativar();

        var resultado = await _handler.Handle(
            new AlterarAtivacaoUsuarioCommand(true),
            CancellationToken.None);

        Assert.True(usuario.Ativo);
        Assert.True(resultado.Ativo);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new AlterarAtivacaoUsuarioCommand(false), CancellationToken.None));
    }

    private Usuario CriarUsuarioParaAtualizacao()
    {
        var usuario = new Usuario("Usuário", "usuario@teste.com");
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        return usuario;
    }
}
