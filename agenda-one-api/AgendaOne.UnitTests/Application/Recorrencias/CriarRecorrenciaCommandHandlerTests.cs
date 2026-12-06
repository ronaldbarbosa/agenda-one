using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Recorrencias.Commands.CriarRecorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using AgendaOne.UnitTests.Application.Atividades;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Recorrencias;

[Trait("RF", "RF17")]
[Trait("RegraNegocio", "RN-REC-01")]
public sealed class CriarRecorrenciaCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IConsultaFeriados> _consultaFeriados = new();
    private readonly CriarRecorrenciaCommandHandler _handler;

    public CriarRecorrenciaCommandHandlerTests()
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

        _handler = new CriarRecorrenciaCommandHandler(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _consultaFeriados.Object);
    }

    [Fact]
    public async Task Deve_criar_recorrencia_para_atividade_do_dono()
    {
        var (agenda, atividade) = ConfigurarAtividadeDoDono();
        var dataFim = DateTime.UtcNow.AddMonths(1);

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecorrenciaAtividade?)null);

        var resultado = await _handler.Handle(
            new CriarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Semanal, dataFim),
            CancellationToken.None);

        Assert.Equal(atividade.Id, resultado.AtividadeId);
        Assert.Equal(TipoRecorrencia.Semanal, resultado.TipoRecorrencia);
        Assert.Equal(dataFim, resultado.DataFim);
        Assert.True(resultado.Ativo);
        Assert.NotEqual(Guid.Empty, agenda.UsuarioId);
        _recorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<RecorrenciaAtividade>()),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_reativar_recorrencia_encerrada()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            DateTime.UtcNow.AddDays(7));
        recorrencia.Encerrar();

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        var resultado = await _handler.Handle(
            new CriarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Mensal, DateTime.UtcNow.AddMonths(2)),
            CancellationToken.None);

        Assert.True(resultado.Ativo);
        Assert.Equal(TipoRecorrencia.Mensal, resultado.TipoRecorrencia);
        _recorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<RecorrenciaAtividade>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_quando_recorrencia_ativa_ja_existe()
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

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new CriarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Semanal, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = CriarAgenda(Guid.NewGuid());
        var atividade = CriarAtividade(agenda.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(atividade.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterParaAtualizacaoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(
                new CriarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (agenda, atividade) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                new CriarRecorrenciaCommand(atividade.Id, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(7)),
                CancellationToken.None));
    }


    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_da_recorrencia_conflita()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono();
        var outra = AtividadeFactory.CriarAtividade(
            atividade.AgendaId,
            atividade.DataInicio.AddDays(7),
            atividade.DataFim.AddDays(7));

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecorrenciaAtividade?)null);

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
                new CriarRecorrenciaCommand(
                    atividade.Id,
                    TipoRecorrencia.Semanal,
                    atividade.DataInicio.AddDays(14)),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_ignorar_conflito_quando_atividade_permite_conflito()
    {
        var (_, atividade) = ConfigurarAtividadeDoDono(permiteConflito: true);

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((RecorrenciaAtividade?)null);

        await _handler.Handle(
            new CriarRecorrenciaCommand(
                atividade.Id,
                TipoRecorrencia.Semanal,
                atividade.DataInicio.AddDays(14)),
            CancellationToken.None);

        _atividadeRepository.Verify(
            repositorio => repositorio.ListarParaConflitoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private (Agenda Agenda, Atividade Atividade) ConfigurarAtividadeDoDono(
        bool permiteConflito = false)
    {
        var donoId = Guid.NewGuid();
        var agenda = CriarAgenda(donoId);
        var atividade = CriarAtividade(agenda.Id, permiteConflito);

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

    private static Agenda CriarAgenda(Guid usuarioId) =>
        new(
            usuarioId,
            "Trabalho",
            null,
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2));

    private static Atividade CriarAtividade(Guid agendaId, bool permiteConflito = false) =>
        new(
            agendaId,
            "Reunião",
            null,
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(2),
            permiteConflito,
            null);
}
