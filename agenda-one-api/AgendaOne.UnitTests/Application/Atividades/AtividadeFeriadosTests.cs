using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Domain.Entities;
using Moq;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RegraNegocio", "RN-FER-02")]
[Trait("RegraNegocio", "RN-FER-03")]
public sealed class AtividadeFeriadosTests
{
    private static readonly DateTime Feriado =
        new(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Deve_separar_intervalos_ignorados_em_feriado()
    {
        var consulta = new ConsultaFeriadosFake(Feriado);
        var ativo = new IntervaloOcorrencia(Feriado.AddDays(1), Feriado.AddDays(1).AddHours(1));
        var ignorado = new IntervaloOcorrencia(Feriado, Feriado.AddHours(1));

        var resultado = await AtividadeFeriados.SepararAsync(
            consulta,
            permiteFeriados: false,
            [ativo, ignorado],
            CancellationToken.None);

        var ativa = Assert.Single(resultado.Ativas);
        Assert.Equal(ativo, ativa);
        var ignorada = Assert.Single(resultado.Ignoradas);
        Assert.Equal(ignorado, ignorada);
    }

    [Fact]
    public async Task Deve_permitir_intervalos_em_feriado_quando_agenda_permite()
    {
        var consulta = new ConsultaFeriadosFake(Feriado);
        var intervalo = new IntervaloOcorrencia(Feriado, Feriado.AddHours(1));

        var resultado = await AtividadeFeriados.SepararAsync(
            consulta,
            permiteFeriados: true,
            [intervalo],
            CancellationToken.None);

        Assert.Single(resultado.Ativas);
        Assert.Empty(resultado.Ignoradas);
        Assert.Equal(0, consulta.Chamadas);
    }

    [Fact]
    public async Task Deve_bloquear_atividade_unica_em_feriado()
    {
        var consulta = new ConsultaFeriadosFake(Feriado);
        var intervalo = new IntervaloOcorrencia(Feriado, Feriado.AddHours(1));

        var excecao = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            AtividadeFeriados.ValidarAsync(
                consulta,
                permiteFeriados: false,
                [intervalo],
                CancellationToken.None));

        Assert.Contains("01/01/2025", excecao.Message);
    }

    [Fact]
    public async Task Deve_ignorar_consulta_quando_agenda_permite_feriados_na_validacao()
    {
        var consulta = new ConsultaFeriadosFake(Feriado);
        var intervalo = new IntervaloOcorrencia(Feriado, Feriado.AddHours(1));

        await AtividadeFeriados.ValidarAsync(
            consulta,
            permiteFeriados: true,
            [intervalo],
            CancellationToken.None);

        Assert.Equal(0, consulta.Chamadas);
    }

    [Fact]
    public async Task Deve_registrar_tombstone_de_ocorrencia_ignorada()
    {
        var atividadeId = Guid.NewGuid();
        var intervalo = new IntervaloOcorrencia(Feriado, Feriado.AddHours(1));
        AtividadeOcorrencia? ocorrencia = null;
        var repositorio = new Mock<IAtividadeOcorrenciaRepository>();
        repositorio
            .Setup(repo => repo.ObterAsync(
                atividadeId,
                intervalo.Inicio,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => ocorrencia);
        repositorio
            .Setup(repo => repo.Adicionar(It.IsAny<AtividadeOcorrencia>()))
            .Callback<AtividadeOcorrencia>(adicionada => ocorrencia = adicionada);

        await AtividadeFeriados.RegistrarIgnoradasAsync(
            repositorio.Object,
            atividadeId,
            [intervalo],
            CancellationToken.None);

        Assert.NotNull(ocorrencia);
        Assert.True(ocorrencia!.Removida);
        Assert.Equal(atividadeId, ocorrencia.AtividadeId);
        Assert.Equal(intervalo.Inicio, ocorrencia.DataInicioOriginal);
        repositorio.Verify(
            repo => repo.Adicionar(It.IsAny<AtividadeOcorrencia>()),
            Times.Once);
    }

    private sealed class ConsultaFeriadosFake(params DateTime[] feriados) : IConsultaFeriados
    {
        private readonly HashSet<DateOnly> _feriados =
            feriados.Select(DateOnly.FromDateTime).ToHashSet();

        public int Chamadas { get; private set; }

        public Task<bool> EhFeriadoNacionalAsync(
            DateOnly data,
            CancellationToken cancellationToken)
        {
            Chamadas++;
            return Task.FromResult(_feriados.Contains(data));
        }

        public Task<IReadOnlyList<FeriadoNacional>> ListarNacionaisAsync(
            DateOnly dataInicio,
            DateOnly dataFim,
            CancellationToken cancellationToken)
        {
            Chamadas++;
            var encontrados = _feriados
                .Where(data => data >= dataInicio && data <= dataFim)
                .Select(data => new FeriadoNacional(data, "Feriado"))
                .ToArray();
            return Task.FromResult<IReadOnlyList<FeriadoNacional>>(encontrados);
        }
    }
}
