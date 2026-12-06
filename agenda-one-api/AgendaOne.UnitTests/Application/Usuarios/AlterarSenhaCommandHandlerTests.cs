using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;
using MediatR;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class AlterarSenhaCommandHandlerTests
{
    private const string SenhaAtual = "Senha@123";
    private const string NovaSenha = "NovaSenha@456";

    private readonly Mock<IAutenticacaoService> _autenticacaoService = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly AlterarSenhaCommandHandler _handler;

    public AlterarSenhaCommandHandlerTests()
    {
        _handler = new AlterarSenhaCommandHandler(
            _autenticacaoService.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-04")]
    public async Task Deve_alterar_senha_do_usuario_autenticado()
    {
        var usuarioId = Guid.NewGuid();
        _usuarioAtual.SetupGet(usuario => usuario.UsuarioId).Returns(usuarioId);

        var resultado = await _handler.Handle(
            new AlterarSenhaCommand(SenhaAtual, NovaSenha),
            CancellationToken.None);

        Assert.Equal(Unit.Value, resultado);
        _autenticacaoService.Verify(
            servico => servico.AlterarSenhaAsync(
                usuarioId,
                SenhaAtual,
                NovaSenha,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-04")]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuario => usuario.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new AlterarSenhaCommand(SenhaAtual, NovaSenha), CancellationToken.None));

        _autenticacaoService.Verify(
            servico => servico.AlterarSenhaAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
