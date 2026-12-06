using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Usuarios;

[Trait("RF", "RF07")]
public sealed class CriarUsuarioCommandHandlerTests
{
    private readonly Mock<IAutenticacaoService> _autenticacaoService = new();
    private readonly Mock<IUsuarioRepository> _usuarioRepository = new();
    private readonly CriarUsuarioCommandHandler _handler;

    public CriarUsuarioCommandHandlerTests()
    {
        _handler = new CriarUsuarioCommandHandler(
            _autenticacaoService.Object,
            _usuarioRepository.Object);
    }

    [Fact]
    public async Task Deve_criar_usuario_e_credencial()
    {
        var resultado = await _handler.Handle(
            new CriarUsuarioCommand("  Maria  ", "  maria@teste.com  ", "SenhaForte1!"),
            CancellationToken.None);

        Assert.Equal("Maria", resultado.Nome);
        Assert.Equal("maria@teste.com", resultado.Email);
        _usuarioRepository.Verify(
            repositorio => repositorio.Adicionar(
                It.Is<Usuario>(usuario => usuario.Id == resultado.Id && usuario.Email == "maria@teste.com")),
            Times.Once);
        _autenticacaoService.Verify(
            servico => servico.CriarCredencialAsync(
                resultado.Id,
                "maria@teste.com",
                "SenhaForte1!",
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_propagar_erro_ao_criar_credencial()
    {
        _autenticacaoService
            .Setup(servico => servico.CriarCredencialAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Email já cadastrado."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new CriarUsuarioCommand("Maria", "maria@teste.com", "SenhaForte1!"),
                CancellationToken.None));
    }
}
