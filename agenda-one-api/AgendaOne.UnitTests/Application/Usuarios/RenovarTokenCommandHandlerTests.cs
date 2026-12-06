using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Usuarios.Commands.RenovarToken;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class RenovarTokenCommandHandlerTests
{
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly RenovarTokenCommandHandler _handler;

    public RenovarTokenCommandHandlerTests()
    {
        _handler = new RenovarTokenCommandHandler(
            _usuarioRepository.Object,
            _tokenService.Object);
    }

    [Fact]
    public async Task Deve_renovar_tokens_quando_token_renovacao_valido()
    {
        var usuario = new Usuario("Usuário", "usuario@teste.com");
        var expiraEm = DateTime.UtcNow.AddHours(1);
        var renovacaoExpiraEm = DateTime.UtcNow.AddDays(7);

        _tokenService
            .Setup(servico => servico.ValidarTokenRenovacao("refresh-valido"))
            .Returns(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _tokenService
            .Setup(servico => servico.GerarToken(usuario.Id, usuario.Email))
            .Returns(new TokenAcessoDto("novo-token", expiraEm, "novo-refresh", renovacaoExpiraEm));

        var resultado = await _handler.Handle(
            new RenovarTokenCommand("refresh-valido"),
            CancellationToken.None);

        Assert.Equal("novo-token", resultado.Token);
        Assert.Equal("novo-refresh", resultado.TokenRenovacao);
        Assert.Equal(usuario.Id, resultado.Usuario.Id);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_token_renovacao_invalido()
    {
        _tokenService
            .Setup(servico => servico.ValidarTokenRenovacao("refresh-invalido"))
            .Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new RenovarTokenCommand("refresh-invalido"), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_encontrado()
    {
        var usuarioId = Guid.NewGuid();
        _tokenService
            .Setup(servico => servico.ValidarTokenRenovacao("refresh-valido"))
            .Returns(usuarioId);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new RenovarTokenCommand("refresh-valido"), CancellationToken.None));
    }
}
