using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF01")]
[Trait("RegraNegocio", "RN-ATI-02")]
[Trait("RegraNegocio", "RN-ATI-05")]
[Trait("RegraNegocio", "RN-CON-01")]
public sealed class CriarAtividadeCommandHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly Mock<IConsultaFeriados> _consultaFeriados = new();
    private readonly CriarAtividadeCommandHandler _handler;

    public CriarAtividadeCommandHandlerTests()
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

        _handler = new CriarAtividadeCommandHandler(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _agendaRepository.Object,
            _unitOfWork.Object,
            _usuarioAtual.Object,
            _consultaFeriados.Object);
    }

    [Fact]
    public async Task Deve_criar_atividade_para_dono()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();

        var resultado = await _handler.Handle(CriarCommand(agenda.Id), CancellationToken.None);

        Assert.Equal(agenda.Id, resultado.AgendaId);
        Assert.Equal("Reunião", resultado.Titulo);
        Assert.Empty(resultado.Ocorrencias);
        _atividadeRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<Atividade>()),
            Times.Once);
        _unitOfWork.Verify(
            unitOfWork => unitOfWork.SalvarAlteracoesAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_quando_data_de_inicio_nao_e_futura()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();
        var inicio = DateTime.UtcNow.AddHours(-1);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                CriarCommand(agenda.Id) with
                {
                    DataInicio = inicio,
                    DataFim = inicio.AddHours(1)
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agenda.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(CriarCommand(agenda.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_inativa()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid(), ativo: false);
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(agenda.UsuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agenda.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(CriarCommand(agenda.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_existe_conflito()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();
        var inicio = DateTime.UtcNow.AddHours(1);
        var existente = AtividadeFactory.CriarAtividade(agenda.Id, inicio, inicio.AddHours(1));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConflitoAsync(
                agenda.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existente });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(
                CriarCommand(agenda.Id) with
                {
                    DataInicio = inicio.AddMinutes(30),
                    DataFim = inicio.AddMinutes(90)
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_permitir_conflito_quando_atividade_permite()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();

        var resultado = await _handler.Handle(
            CriarCommand(agenda.Id) with { PermiteConflito = true },
            CancellationToken.None);

        Assert.True(resultado.PermiteConflito);
        _atividadeRepository.Verify(
            repositorio => repositorio.ListarParaConflitoAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_criar_recorrencia_e_registrar_ocorrencias_em_feriado()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();
        var inicio = DateTime.UtcNow.AddDays(1);
        _consultaFeriados
            .Setup(consulta => consulta.EhFeriadoNacionalAsync(
                DateOnly.FromDateTime(inicio.AddDays(1)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var resultado = await _handler.Handle(
            CriarCommand(agenda.Id) with
            {
                DataInicio = inicio,
                DataFim = inicio.AddHours(1),
                TipoRecorrencia = TipoRecorrencia.Diaria,
                DataFimRecorrencia = inicio.AddDays(2)
            },
            CancellationToken.None);

        Assert.True(resultado.Recorrente);
        _recorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.IsAny<RecorrenciaAtividade>()),
            Times.Once);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.Adicionar(It.Is<AtividadeOcorrencia>(ocorrencia =>
                ocorrencia.DataInicioOriginal == inicio.AddDays(1) &&
                ocorrencia.Removida)),
            Times.Once);
    }

    [Fact]
    public async Task Deve_lancar_quando_duracao_fora_dos_limites_da_agenda()
    {
        var (agenda, _) = ConfigurarAgendaDoDono();
        var inicio = DateTime.UtcNow.AddHours(1);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _handler.Handle(
                CriarCommand(agenda.Id) with
                {
                    DataInicio = inicio,
                    DataFim = inicio.AddHours(3)
                },
                CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_agenda_nao_encontrada()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Agenda?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(CriarCommand(Guid.NewGuid()), CancellationToken.None));
    }

    private (Agenda Agenda, Atividade Atividade) ConfigurarAgendaDoDono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        var atividade = AtividadeFactory.CriarAtividade(agenda.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(agenda.UsuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(agenda.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agenda);

        return (agenda, atividade);
    }

    private static CriarAtividadeCommand CriarCommand(Guid agendaId) =>
        new(
            agendaId,
            "Reunião",
            "Planejamento",
            DateTime.UtcNow.AddHours(1),
            DateTime.UtcNow.AddHours(2),
            false,
            null);
}
