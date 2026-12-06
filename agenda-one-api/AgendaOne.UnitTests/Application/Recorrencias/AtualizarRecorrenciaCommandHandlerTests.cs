using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Recorrencias.Commands.AtualizarRecorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using AgendaOne.UnitTests.Application.Atividades;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Recorrencias;

[Trait("RF", "RF17")]
[Trait("RegraNegocio", "RN-REC-01")]
public sealed class AtualizarRecorrenciaCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IConsultaFeriados> _consultaFeriados = new();
    private readonly AtualizarRecorrenciaCommandHandler _handler;

    public AtualizarRecorrenciaCommandHandlerTests()
    {
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());

        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Atividade>());

        _handler = new AtualizarRecorrenciaCommandHandler(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _consultaFeriados.Object);
    }

    [Fact]
    public async Task Deve_atualizar_recorrencia()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            DateTime.UtcNow.AddDays(7));
        var novaDataFim = DateTime.UtcNow.AddMonths(1);

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        var resultado = await _handler.Handle(
            new AtualizarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Quinzenal, novaDataFim),
            CancellationToken.None);

        Assert.Equal(TipoRecorrencia.Quinzenal, recorrencia.TipoRecorrencia);
        Assert.Equal(novaDataFim, recorrencia.DataFim);
        Assert.Equal(TipoRecorrencia.Quinzenal, resultado.TipoRecorrencia);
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
            _handler.Handle(
                new AtualizarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow),
                CancellationToken.None));
    }


    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_da_recorrencia_conflita()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            atividade.DataInicio.AddDays(14));
        var outra = AtividadeFactory.CriarAtividade(
            atividade.AgendaId,
            atividade.DataInicio.AddDays(7),
            atividade.DataFim.AddDays(7));

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                atividade.AgendaId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { outra });

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecorrenciaAtividade>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new AtualizarRecorrenciaCommand(
                    atividade.Id,
                    TipoRecorrencia.Semanal,
                    atividade.DataInicio.AddDays(14)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new AtualizarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (agenda, atividade) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new AtualizarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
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
            _handler.Handle(
                new AtualizarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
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
            _handler.Handle(
                new AtualizarRecorrenciaCommand(Guid.NewGuid(), TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(
                new AtualizarRecorrenciaCommand(Guid.NewGuid(), TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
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
