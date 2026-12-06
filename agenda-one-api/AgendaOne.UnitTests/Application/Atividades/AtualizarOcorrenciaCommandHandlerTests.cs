using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.AtualizarOcorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF17")]
[Trait("RegraNegocio", "RN-REC-02")]
[Trait("RegraNegocio", "RN-CON-01")]
public sealed class AtualizarOcorrenciaCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IConsultaFeriados> _consultaFeriados = new();
    private readonly AtualizarOcorrenciaCommandHandler _handler;

    public AtualizarOcorrenciaCommandHandlerTests()
    {
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarParaAtualizacaoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecorrenciaAtividade>());
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Atividade>());
        _unitOfWork
            .Setup(unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        _handler = new AtualizarOcorrenciaCommandHandler(
            _atividadeRepository.Object,
            _ocorrenciaRepository.Object,
            _recorrenciaRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _consultaFeriados.Object);
    }

    [Fact]
    public async Task Deve_criar_excecao_individual_para_ocorrencia()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var inicio = atividade.DataInicio.AddHours(3);

        var resultado = await _handler.Handle(
            CriarCommand(atividade, inicio, inicio.AddHours(1)),
            CancellationToken.None);

        Assert.Equal(atividade.DataInicio, resultado.DataInicioOriginal);
        Assert.Equal(inicio, resultado.DataInicio);
        Assert.Equal(inicio.AddHours(1), resultado.DataFim);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.Is<AtividadeOcorrencia>(ocorrencia =>
                ocorrencia.AtividadeId == atividade.Id &&
                ocorrencia.DataInicioOriginal == atividade.DataInicio &&
                ocorrencia.Titulo == "Reunião")),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_atualizar_excecao_individual_existente()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var ocorrencia = new AtividadeOcorrencia(atividade.Id, atividade.DataInicio);
        var inicio = atividade.DataInicio.AddHours(3);

        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ObterAsync(
                atividade.Id,
                atividade.DataInicio,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(ocorrencia);

        await _handler.Handle(
            CriarCommand(atividade, inicio, inicio.AddHours(1)),
            CancellationToken.None);

        Assert.Equal(inicio, ocorrencia.DataInicio);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<AtividadeOcorrencia>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(
                new AtualizarOcorrenciaCommand(
                    Guid.NewGuid(),
                    DateTime.UtcNow,
                    "Reunião",
                    null,
                    DateTime.UtcNow.AddHours(1),
                    DateTime.UtcNow.AddHours(2),
                    false,
                    null),
                CancellationToken.None));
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
            _handler.Handle(
                new AtualizarOcorrenciaCommand(
                    Guid.NewGuid(),
                    DateTime.UtcNow,
                    "Reunião",
                    null,
                    DateTime.UtcNow.AddHours(1),
                    DateTime.UtcNow.AddHours(2),
                    false,
                    null),
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_nao_encontrada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Agenda?)null);
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var (atividade, agenda) = ConfigurarAtividadeDoDono();
        agenda.Inativar();
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_recorrencia_nao_encontrada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_nao_pertence_a_serie()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                CriarCommand(atividade, inicio, inicio.AddHours(1)) with
                {
                    DataInicioOriginal = atividade.DataInicio.AddHours(12)
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_outra_ocorrencia_da_serie_conflita()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var outraOcorrencia = new AtividadeOcorrencia(
            atividade.Id,
            atividade.DataInicio.AddDays(1));
        outraOcorrencia.Atualizar(
            "Reunião",
            null,
            atividade.DataInicio.AddHours(3),
            atividade.DataInicio.AddHours(4),
            false,
            null);
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarParaAtualizacaoAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { outraOcorrencia });
        var inicio = atividade.DataInicio.AddHours(3);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_existe_conflito_com_outra_atividade()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var inicio = atividade.DataInicio.AddHours(3);
        var outra = AtividadeFactory.CriarAtividade(
            atividade.AgendaId,
            inicio,
            inicio.AddHours(1));
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                atividade.AgendaId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { outra });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_fica_antes_do_inicio_da_serie()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var inicio = atividade.DataInicio.AddHours(-1);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));

        Assert.Equal(
            "A data de início da ocorrência deve estar dentro do período da recorrência.",
            erro.Message);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_lancar_quando_ocorrencia_fica_apos_o_fim_da_recorrencia()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        ConfigurarRecorrencia(atividade);
        var inicio = new DateTime(2025, 2, 1, 10, 0, 0, DateTimeKind.Utc);

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(atividade, inicio, inicio.AddHours(1)), CancellationToken.None));

        Assert.Equal(
            "A data de início da ocorrência deve estar dentro do período da recorrência.",
            erro.Message);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Never);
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

    private static AtualizarOcorrenciaCommand CriarCommand(
        Atividade atividade,
        DateTime inicio,
        DateTime fim) =>
        new(
            atividade.Id,
            atividade.DataInicio,
            "Reunião",
            "Planejamento",
            inicio,
            fim,
            false,
            null);
}
