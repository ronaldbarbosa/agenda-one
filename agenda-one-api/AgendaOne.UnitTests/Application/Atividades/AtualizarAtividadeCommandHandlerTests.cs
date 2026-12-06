using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF04")]
[Trait("RegraNegocio", "RN-CON-01")]
public sealed class AtualizarAtividadeCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IConsultaFeriados> _consultaFeriados = new();
    private readonly AtualizarAtividadeCommandHandler _handler;

    public AtualizarAtividadeCommandHandlerTests()
    {
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarParaAtualizacaoAsync(
                It.IsAny<Guid>(),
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

        _handler = new AtualizarAtividadeCommandHandler(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _consultaFeriados.Object);
    }

    [Fact]
    public async Task Deve_atualizar_atividade_do_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var novoInicio = DateTime.UtcNow.AddDays(1);

        var resultado = await _handler.Handle(
            CriarCommand(atividade.Id) with
            {
                Titulo = "Reunião atualizada",
                DataInicio = novoInicio,
                DataFim = novoInicio.AddHours(1)
            },
            CancellationToken.None);

        Assert.Equal("Reunião atualizada", resultado.Titulo);
        Assert.Equal(novoInicio, resultado.DataInicio);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_considerar_ocorrencias_da_recorrencia_no_conflito()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));
        var outra = AtividadeFactory.CriarAtividade(
            atividade.AgendaId,
            new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 1, 15, 11, 0, 0, DateTimeKind.Utc));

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

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                CriarCommand(atividade.Id) with
                {
                    DataInicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc),
                    DataFim = new DateTime(2025, 1, 1, 11, 0, 0, DateTimeKind.Utc)
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_limpar_excecoes_e_registrar_ignoradas_ao_atualizar_recorrente()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            new DateTime(2025, 1, 3, 0, 0, 0, DateTimeKind.Utc));
        var excecao = new AtividadeOcorrencia(atividade.Id, inicio.AddDays(2));
        excecao.Atualizar(
            "Reunião",
            null,
            inicio.AddDays(2).AddHours(2),
            inicio.AddDays(2).AddHours(3),
            false,
            null);

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarParaAtualizacaoAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { excecao });
        _consultaFeriados
            .Setup(consulta => consulta.EhFeriadoNacionalAsync(
                DateOnly.FromDateTime(inicio.AddDays(1)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _handler.Handle(
            CriarCommand(atividade.Id) with
            {
                DataInicio = inicio,
                DataFim = inicio.AddHours(1)
            },
            CancellationToken.None);

        Assert.True(resultado.Recorrente);
        Assert.Null(excecao.DataInicio);
        Assert.Null(excecao.DataFim);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.Is<AtividadeOcorrencia>(ocorrencia =>
                ocorrencia.DataInicioOriginal == inicio.AddDays(1) &&
                ocorrencia.Removida)),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(CriarCommand(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade.Id), CancellationToken.None));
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
            _handler.Handle(CriarCommand(Guid.NewGuid()), CancellationToken.None));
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

    private static AtualizarAtividadeCommand CriarCommand(Guid id) =>
        new(
            id,
            "Reunião",
            "Planejamento",
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1),
            false,
            null);
}
