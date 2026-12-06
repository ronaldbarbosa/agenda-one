using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Features.Usuarios.Commands.AtualizarUsuario;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RegraNegocio", "RN-USU-05")]
[Trait("RegraNegocio", "RN-GER-01")]
public sealed class AtualizarUsuarioCommandHandlerTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IAutenticacaoService> _autenticacaoService = new();
    private readonly AtualizarUsuarioCommandHandler _handler;

    public AtualizarUsuarioCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new AtualizarUsuarioCommandHandler(
            _usuarioRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _autenticacaoService.Object);
    }

    [Fact]
    public async Task Deve_atualizar_nome_e_email_do_usuario_autenticado()
    {
        var usuario = new Usuario("Nome Antigo", "antigo@teste.com");
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _autenticacaoService
            .Setup(servico => servico.AlterarEmailAsync(usuario.Id, "novo@teste.com", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var resultado = await _handler.Handle(
            new AtualizarUsuarioCommand("Nome Novo", "novo@teste.com"),
            CancellationToken.None);

        Assert.Equal("Nome Novo", usuario.Nome);
        Assert.Equal("novo@teste.com", usuario.Email);
        Assert.Equal("Nome Novo", resultado.Nome);
        Assert.Equal("novo@teste.com", resultado.Email);
        _autenticacaoService.Verify(
            servico => servico.AlterarEmailAsync(usuario.Id, "novo@teste.com", It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Nao_deve_alterar_credencial_quando_email_nao_mudar()
    {
        var usuario = new Usuario("Nome Antigo", "usuario@teste.com");
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        await _handler.Handle(
            new AtualizarUsuarioCommand("Nome Novo", "USUARIO@teste.com"),
            CancellationToken.None);

        Assert.Equal("Nome Novo", usuario.Nome);
        Assert.Equal("usuario@teste.com", usuario.Email);
        _autenticacaoService.Verify(
            servico => servico.AlterarEmailAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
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
            _handler.Handle(
                new AtualizarUsuarioCommand("Nome Novo", "usuario@teste.com"),
                CancellationToken.None));

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(
                new AtualizarUsuarioCommand("Nome Novo", "usuario@teste.com"),
                CancellationToken.None));
    }
}
