using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Usuarios.Commands.Login;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

public sealed class LoginCommandHandlerTests
{
    private const string Email = "usuario@teste.com";
    private const string Senha = "Senha@123";

    private readonly Mock<IAutenticacaoService> _autenticacaoService = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _handler = new LoginCommandHandler(
            _autenticacaoService.Object,
            _usuarioRepository.Object,
            _tokenService.Object);
    }

    [Fact]
    [Trait("RF", "RF08")]
    public async Task Deve_retornar_token_e_usuario_quando_credenciais_validas()
    {
        var usuario = new Usuario("Usuário", Email);
        var expiraEm = DateTime.UtcNow.AddHours(1);
        var renovacaoExpiraEm = DateTime.UtcNow.AddDays(7);

        _autenticacaoService
            .Setup(servico => servico.AutenticarAsync(Email, Senha, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario.Id);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuario.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _tokenService
            .Setup(servico => servico.GerarToken(usuario.Id, usuario.Email))
            .Returns(new TokenAcessoDto("token-jwt", expiraEm, "refresh-jwt", renovacaoExpiraEm));

        var resultado = await _handler.Handle(
            new LoginCommand(Email, Senha),
            CancellationToken.None);

        Assert.Equal("token-jwt", resultado.Token);
        Assert.Equal(expiraEm, resultado.ExpiraEm);
        Assert.Equal("refresh-jwt", resultado.TokenRenovacao);
        Assert.Equal(renovacaoExpiraEm, resultado.RenovacaoExpiraEm);
        Assert.Equal(usuario.Id, resultado.Usuario.Id);
        Assert.Equal(usuario.Nome, resultado.Usuario.Nome);
        Assert.Equal(usuario.Email, resultado.Usuario.Email);
    }

    [Fact]
    [Trait("RF", "RF08")]
    public async Task Deve_lancar_nao_autorizado_quando_credenciais_invalidas()
    {
        _autenticacaoService
            .Setup(servico => servico.AutenticarAsync(Email, Senha, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new LoginCommand(Email, Senha), CancellationToken.None));

        _tokenService.Verify(
            servico => servico.GerarToken(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    [Trait("RF", "RF08")]
    public async Task Deve_lancar_quando_usuario_nao_encontrado()
    {
        var usuarioId = Guid.NewGuid();

        _autenticacaoService
            .Setup(servico => servico.AutenticarAsync(Email, Senha, It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioId);
        _usuarioRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(usuarioId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new LoginCommand(Email, Senha), CancellationToken.None));

        _tokenService.Verify(
            servico => servico.GerarToken(It.IsAny<Guid>(), It.IsAny<string>()),
            Times.Never);
    }
}
