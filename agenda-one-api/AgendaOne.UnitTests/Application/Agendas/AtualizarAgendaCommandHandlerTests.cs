using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF13")]
[Trait("RegraNegocio", "RN-AGE-02")]
public sealed class AtualizarAgendaCommandHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly AtualizarAgendaCommandHandler _handler;

    public AtualizarAgendaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new AtualizarAgendaCommandHandler(
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_atualizar_agenda_do_dono()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgenda(usuarioId);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        var resultado = await _handler.Handle(
            new AtualizarAgendaCommand(
                agenda.Id,
                "Estudos",
                "Agenda de estudos",
                true,
                TimeSpan.FromHours(1),
                TimeSpan.FromHours(4)),
            CancellationToken.None);

        Assert.Equal("Estudos", agenda.Titulo);
        Assert.Equal("Agenda de estudos", agenda.Descricao);
        Assert.True(agenda.PermiteFeriados);
        Assert.Equal(TimeSpan.FromHours(1), agenda.DuracaoMinimaAtividade);
        Assert.Equal("Estudos", resultado.Titulo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = CriarAgenda(Guid.NewGuid());
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(CriarCommand(agenda.Id), CancellationToken.None));

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgenda(usuarioId);
        agenda.Inativar();

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(agenda.Id), CancellationToken.None));

        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static AtualizarAgendaCommand CriarCommand(Guid id) =>
        new(id, "Estudos", null, false, TimeSpan.FromMinutes(30), TimeSpan.FromHours(2));

    private static Agenda CriarAgenda(Guid usuarioId) =>
        new(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
}
