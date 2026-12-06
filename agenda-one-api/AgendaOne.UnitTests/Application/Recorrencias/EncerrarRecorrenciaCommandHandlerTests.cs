using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Recorrencias.Commands.EncerrarRecorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Recorrencias;

[Trait("RF", "RF17")]
[Trait("RegraNegocio", "RN-REC-03")]
public sealed class EncerrarRecorrenciaCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly EncerrarRecorrenciaCommandHandler _handler;

    public EncerrarRecorrenciaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new EncerrarRecorrenciaCommandHandler(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _recorrenciaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_encerrar_recorrencia()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            DateTime.UtcNow.AddDays(7));

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        await _handler.Handle(new EncerrarRecorrenciaCommand(atividade.Id), CancellationToken.None);

        Assert.False(recorrencia.Ativo);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_quando_recorrencia_nao_encontrada()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecorrenciaAtividade?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new EncerrarRecorrenciaCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(new EncerrarRecorrenciaCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (agenda, atividade) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(new EncerrarRecorrenciaCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_nao_encontrada()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Agenda?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new EncerrarRecorrenciaCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_atividade_nao_encontrada()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Atividade?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new EncerrarRecorrenciaCommand(Guid.NewGuid()), CancellationToken.None));
    }

    private (Agenda Agenda, Atividade Atividade) ConfigurarAtividadeDoDono()
    {
        var donoId = Guid.NewGuid();
        var agenda = new Agenda(
            donoId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));
        var atividade = new Atividade(
            agenda.Id,
            "Reunião",
            null,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(2),
            false,
            null);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(donoId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(atividade.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return (agenda, atividade);
    }
}
