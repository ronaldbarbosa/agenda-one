using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF10")]
public sealed class CriarAgendaCommandHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly CriarAgendaCommandHandler _handler;

    public CriarAgendaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new CriarAgendaCommandHandler(
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_criar_agenda_para_usuario_autenticado()
    {
        var usuarioId = Guid.NewGuid();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);

        var resultado = await _handler.Handle(
            new CriarAgendaCommand(
                "Trabalho",
                "Agenda profissional",
                false,
                TimeSpan.FromMinutes(30),
                TimeSpan.FromHours(2)),
            CancellationToken.None);

        Assert.Equal(usuarioId, resultado.UsuarioId);
        Assert.Equal("Trabalho", resultado.Titulo);
        Assert.Equal("Agenda profissional", resultado.Descricao);
        Assert.True(resultado.Ativo);
        _agendaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<Agenda>()),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(
                new CriarAgendaCommand(
                    "Trabalho",
                    null,
                    false,
                    TimeSpan.FromMinutes(30),
                    TimeSpan.FromHours(2)),
                CancellationToken.None));

        _agendaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<Agenda>()),
            Times.Never);
    }
}
