using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF03")]
[Trait("RegraNegocio", "RN-REC-02")]
public sealed class ObterAtividadeQueryHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ObterAtividadeQueryHandler _handler;

    public ObterAtividadeQueryHandlerTests()
    {
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());

        _handler = new ObterAtividadeQueryHandler(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _agendaRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_obter_atividade_com_ocorrencias_no_periodo()
    {
        var (atividade, recorrencia) = ConfigurarAcesso();
        var periodoInicio = new DateTime(2025, 1, 14, 0, 0, 0, DateTimeKind.Utc);
        var periodoFim = new DateTime(2025, 1, 20, 23, 59, 59, DateTimeKind.Utc);

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ObterPorAtividadeAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(recorrencia);

        var resultado = await _handler.Handle(
            new ObterAtividadeQuery(atividade.Id, periodoInicio, periodoFim),
            CancellationToken.None);

        Assert.Equal(atividade.Id, resultado.Id);
        var ocorrencia = Assert.Single(resultado.Ocorrencias);
        Assert.Equal(new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc), ocorrencia.DataInicio);
    }

    [Fact]
    public async Task Deve_obter_atividade_sem_ocorrencias_quando_periodo_nao_informado()
    {
        var (atividade, _) = ConfigurarAcesso();

        var resultado = await _handler.Handle(
            new ObterAtividadeQuery(atividade.Id),
            CancellationToken.None);

        Assert.Equal(atividade.Id, resultado.Id);
        Assert.Empty(resultado.Ocorrencias);
    }

    [Fact]
    public async Task Deve_lancar_quando_atividade_nao_encontrada()
    {
        var usuarioId = Guid.NewGuid();
        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Atividade?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterAtividadeQuery(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task Deve_lancar_quando_usuario_nao_tem_acesso()
    {
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid());
        var usuarioId = Guid.NewGuid();

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                atividade.AgendaId,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(new ObterAtividadeQuery(atividade.Id), CancellationToken.None));
    }

    private (Atividade Atividade, RecorrenciaAtividade Recorrencia) ConfigurarAcesso()
    {
        var agendaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _atividadeRepository
            .Setup(repositorio => repositorio.ObterPorIdAsync(
                atividade.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(atividade);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                agendaId,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        return (atividade, recorrencia);
    }
}
