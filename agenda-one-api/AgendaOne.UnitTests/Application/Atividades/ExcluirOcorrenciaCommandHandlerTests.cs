using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.ExcluirOcorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF17")]
[Trait("RegraNegocio", "RN-REC-03")]
public sealed class ExcluirOcorrenciaCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ExcluirOcorrenciaCommandHandler _handler;

    public ExcluirOcorrenciaCommandHandlerTests()
    {
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new ExcluirOcorrenciaCommandHandler(
            _atividadeRepository.Object,
            _ocorrenciaRepository.Object,
            _recorrenciaRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_remover_ocorrencia_existente()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var ocorrencia = new AtividadeOcorrencia(atividade.Id, atividade.DataInicio);
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ObterAsync(
                atividade.Id,
                atividade.DataInicio,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ocorrencia);

        await _handler.Handle(
            new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio),
            CancellationToken.None);

        Assert.True(ocorrencia.Removida);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<AtividadeOcorrencia>()),
            Times.Never);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_criar_excecao_removida_quando_nao_existe()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ObterAsync(
                atividade.Id,
                atividade.DataInicio,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((AtividadeOcorrencia?)null);

        await _handler.Handle(
            new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio),
            CancellationToken.None);

        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.Is<AtividadeOcorrencia>(ocorrencia =>
                ocorrencia.AtividadeId == atividade.Id &&
                ocorrencia.DataInicioOriginal == atividade.DataInicio &&
                ocorrencia.Removida)),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_recorrencia_nao_encontrada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_nao_pertence_a_serie()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                new ExcluirOcorrenciaCommand(atividade.Id, atividade.DataInicio.AddHours(12)),
                CancellationToken.None));
    }

    private (Atividade Atividade, Agenda Agenda) ConfigurarAtividadeDoDono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        var atividade = AtividadeFactory.CriarAtividade(
            agenda.Id,
            new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 1, 1, 11, 0, 0, DateTimeKind.Utc));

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

    private void ConfigurarRecorrencia(Atividade atividade)
    {
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);
    }
}
