using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.ExcluirAtividade;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF05")]
[Trait("RegraNegocio", "RN-REC-04")]
public sealed class ExcluirAtividadeCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ExcluirAtividadeCommandHandler _handler;

    public ExcluirAtividadeCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new ExcluirAtividadeCommandHandler(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_excluir_atividade_e_recorrencia()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            DateTime.UtcNow.AddMonths(1));

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        await _handler.Handle(new ExcluirAtividadeCommand(atividade.Id), CancellationToken.None);

        Assert.True(atividade.FoiExcluido);
        Assert.True(recorrencia.FoiExcluido);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_excluir_atividade_sem_recorrencia()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecorrenciaAtividade?)null);

        await _handler.Handle(new ExcluirAtividadeCommand(atividade.Id), CancellationToken.None);

        Assert.True(atividade.FoiExcluido);
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(new ExcluirAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(new ExcluirAtividadeCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_atividade_nao_encontrada()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Atividade?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ExcluirAtividadeCommand(Guid.NewGuid()), CancellationToken.None));
    }

    private (Atividade Atividade, Agenda Agenda) ConfigurarAtividadeDoDono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        var atividade = AtividadeFactory.CriarAtividade(agenda.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(agenda.UsuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return (atividade, agenda);
    }
}
