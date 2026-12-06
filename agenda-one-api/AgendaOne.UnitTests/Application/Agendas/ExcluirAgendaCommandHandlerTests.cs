using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Agendas.Commands.ExcluirAgenda;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Agendas;

[Trait("RF", "RF14")]
[Trait("RegraNegocio", "RN-AGE-04")]
public sealed class ExcluirAgendaCommandHandlerTests
{
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ExcluirAgendaCommandHandler _handler;

    public ExcluirAgendaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new ExcluirAgendaCommandHandler(
            _agendaRepository.Object,
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_excluir_agenda_atividades_e_recorrencias_logicamente()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgenda(usuarioId);
        var atividade = CriarAtividade(agenda.Id);
        var outraAtividade = CriarAtividade(agenda.Id);
        var recorrencia = CriarRecorrencia(atividade.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarPorAgendaAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atividade, outraAtividade });
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recorrencia });

        await _handler.Handle(new ExcluirAgendaCommand(agenda.Id), CancellationToken.None);

        Assert.True(agenda.FoiExcluido);
        Assert.True(atividade.FoiExcluido);
        Assert.True(outraAtividade.FoiExcluido);
        Assert.True(recorrencia.FoiExcluido);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_excluir_agenda_sem_atividades()
    {
        var usuarioId = Guid.NewGuid();
        var agenda = CriarAgenda(usuarioId);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarPorAgendaAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Atividade>());
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecorrenciaAtividade>());

        await _handler.Handle(new ExcluirAgendaCommand(agenda.Id), CancellationToken.None);

        Assert.True(agenda.FoiExcluido);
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
            _handler.Handle(new ExcluirAgendaCommand(agenda.Id), CancellationToken.None));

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
            _handler.Handle(new ExcluirAgendaCommand(agenda.Id), CancellationToken.None));

        Assert.False(agenda.FoiExcluido);
    }

    private static Agenda CriarAgenda(Guid usuarioId) =>
        new(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

    private static Atividade CriarAtividade(Guid agendaId) =>
        new(
            agendaId,
            "Reunião",
            null,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(2),
            false,
            null);

    private static RecorrenciaAtividade CriarRecorrencia(Guid atividadeId) =>
        new(atividadeId, TipoRecorrencia.Semanal, DateTime.UtcNow.AddDays(7));
}
