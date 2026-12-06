using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Features.Recorrencias.Queries.ObterRecorrencia;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using AgendaOne.UnitTests.Application.Atividades;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Recorrencias;

[Trait("RF", "RF17")]
public sealed class ObterRecorrenciaQueryHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ObterRecorrenciaQueryHandler _handler;

    public ObterRecorrenciaQueryHandlerTests()
    {
        _handler = new ObterRecorrenciaQueryHandler(
            _atividadeRepository.Object,
            _agendaRepository.Object,
            _recorrenciaRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_obter_recorrencia_da_atividade_do_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        var resultado = await _handler.Handle(
            new ObterRecorrenciaQuery(atividade.Id),
            CancellationToken.None);

        Assert.Equal(recorrencia.Id, resultado.Id);
        Assert.Equal(TipoRecorrencia.Semanal, resultado.TipoRecorrencia);
        Assert.True(resultado.Ativo);
    }

    [Fact]
    public async Task Deve_lancar_nao_autorizado_quando_usuario_nao_autenticado()
    {
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns((Guid?)null);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _handler.Handle(new ObterRecorrenciaQuery(Guid.NewGuid()), CancellationToken.None));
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
            _handler.Handle(new ObterRecorrenciaQuery(Guid.NewGuid()), CancellationToken.None));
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

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterRecorrenciaQuery(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_proibido_quando_usuario_nao_e_dono()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(Guid.NewGuid());

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _handler.Handle(new ObterRecorrenciaQuery(atividade.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_recorrencia_nao_encontrada()
    {
        var (atividade, _) = ConfigurarAtividadeDoDono();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterRecorrenciaQuery(atividade.Id), CancellationToken.None));
    }

    private (Atividade Atividade, Agenda Agenda) ConfigurarAtividadeDoDono()
    {
        var agenda = AtividadeFactory.CriarAgenda(Guid.NewGuid());
        var atividade = AtividadeFactory.CriarAtividade(agenda.Id);

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(agenda.UsuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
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
