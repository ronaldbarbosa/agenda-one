using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RF", "RF02")]
[Trait("RegraNegocio", "RN-REC-02")]
public sealed class ListarAtividadesQueryHandlerTests
{
    private readonly Mock<IAtividadeRepository> _atividadeRepository = new();
    private readonly Mock<IRecorrenciaAtividadeRepository> _recorrenciaRepository = new();
    private readonly Mock<IAtividadeOcorrenciaRepository> _ocorrenciaRepository = new();
    private readonly Mock<IAgendaRepository> _agendaRepository = new();
    private readonly Mock<IUsuarioAtual> _usuarioAtual = new();
    private readonly ListarAtividadesQueryHandler _handler;

    public ListarAtividadesQueryHandlerTests()
    {
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AtividadeOcorrencia>());

        _handler = new ListarAtividadesQueryHandler(
            _atividadeRepository.Object,
            _recorrenciaRepository.Object,
            _ocorrenciaRepository.Object,
            _agendaRepository.Object,
            _usuarioAtual.Object);
    }

    [Fact]
    public async Task Deve_listar_atividades_paginadas_com_filtros()
    {
        var agendaId = ConfigurarAcesso();
        var primeira = AtividadeFactory.CriarAtividade(
            agendaId,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1));
        var segunda = AtividadeFactory.CriarAtividade(
            agendaId,
            DateTime.UtcNow.AddDays(2),
            DateTime.UtcNow.AddDays(2).AddHours(1));
        var terceira = AtividadeFactory.CriarAtividade(
            agendaId,
            DateTime.UtcNow.AddDays(3),
            DateTime.UtcNow.AddDays(3).AddHours(1));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                StatusAtividade.Agendado,
                "Reun",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { primeira, segunda, terceira });

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecorrenciaAtividade>());

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(agendaId, StatusAtividade.Agendado, "Reun", null, null, 2, 1),
            CancellationToken.None);

        Assert.Single(resultado.Itens);
        Assert.Equal(segunda.Id, resultado.Itens[0].Id);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(3, resultado.Total);
        Assert.Equal(3, resultado.TotalPaginas);
        Assert.Empty(resultado.Itens[0].Ocorrencias);
    }

    [Fact]
    public async Task Deve_incluir_recorrente_e_expandir_ocorrencias_no_periodo()
    {
        var agendaId = ConfigurarAcesso();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atividade });

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recorrencia });

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(
                agendaId,
                null,
                null,
                new DateTime(2025, 1, 14, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 1, 20, 23, 59, 59, DateTimeKind.Utc)),
            CancellationToken.None);

        var item = Assert.Single(resultado.Itens);
        var ocorrencia = Assert.Single(item.Ocorrencias);
        Assert.Equal(new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc), ocorrencia.DataInicio);
        Assert.Equal(new DateTime(2025, 1, 15, 11, 0, 0, DateTimeKind.Utc), ocorrencia.DataFim);
    }

    [Fact]
    public async Task Deve_ignorar_atividade_sem_ocorrencia_no_periodo()
    {
        var agendaId = ConfigurarAcesso();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atividade });

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recorrencia });

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(
                agendaId,
                null,
                null,
                new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 2, 28, 23, 59, 59, DateTimeKind.Utc)),
            CancellationToken.None);

        Assert.Empty(resultado.Itens);
        Assert.Equal(0, resultado.Total);
    }

    [Fact]
    public async Task Deve_lancar_quando_usuario_nao_tem_acesso()
    {
        var agendaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                agendaId,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _handler.Handle(
                new ListarAtividadesQuery(agendaId, null, null, null, null),
                CancellationToken.None));

        _atividadeRepository.Verify(
            repositorio => repositorio.ListarParaConsultaAsync(
                It.IsAny<Guid>(),
                It.IsAny<StatusAtividade?>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_retornar_sem_ocorrencias_quando_periodo_nao_informado()
    {
        var agendaId = ConfigurarAcesso();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atividade });

        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recorrencia });

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(agendaId, null, null, null, null),
            CancellationToken.None);

        Assert.Single(resultado.Itens);
        Assert.Empty(resultado.Itens[0].Ocorrencias);
    }

    [Fact]
    public async Task Deve_listar_sem_atividades_quando_nao_ha_registros()
    {
        var agendaId = ConfigurarAcesso();
        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Atividade>());

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(agendaId, null, null, null, null),
            CancellationToken.None);

        Assert.Empty(resultado.Itens);
        Assert.Equal(0, resultado.Total);
        _recorrenciaRepository.Verify(
            repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
        _ocorrenciaRepository.Verify(
            repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Deve_usar_excecao_individual_na_listagem()
    {
        var agendaId = ConfigurarAcesso();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));
        var excecao = new AtividadeOcorrencia(atividade.Id, inicio.AddDays(14));
        excecao.Atualizar(
            "Exceção",
            "Alterada",
            inicio.AddDays(14).AddHours(1),
            inicio.AddDays(14).AddHours(2),
            true,
            10);

        _atividadeRepository
            .Setup(repositorio => repositorio.ListarParaConsultaAsync(
                agendaId,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { atividade });
        _recorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { recorrencia });
        _ocorrenciaRepository
            .Setup(repositorio => repositorio.ListarPorAtividadesAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { excecao });

        var resultado = await _handler.Handle(
            new ListarAtividadesQuery(
                agendaId,
                null,
                null,
                inicio.AddDays(14),
                inicio.AddDays(15)),
            CancellationToken.None);

        var ocorrencia = Assert.Single(Assert.Single(resultado.Itens).Ocorrencias);
        Assert.Equal("Exceção", ocorrencia.Titulo);
        Assert.Equal("Alterada", ocorrencia.Descricao);
        Assert.True(ocorrencia.PermiteConflito);
        Assert.Equal(10, ocorrencia.AntecedenciaNotificacaoMinutos);
    }

    private Guid ConfigurarAcesso()
    {
        var agendaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();

        _usuarioAtual.SetupGet(usuarioAtual => usuarioAtual.UsuarioId).Returns(usuarioId);
        _agendaRepository
            .Setup(repositorio => repositorio.PossuiAcessoAsync(
                agendaId,
                usuarioId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        return agendaId;
    }
}
