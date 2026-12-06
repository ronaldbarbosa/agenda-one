using AgendaOne.Application.Common;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Xunit;

namespace AgendaOne.UnitTests.Application.Atividades;

[Trait("RegraNegocio", "RN-REC-02")]
[Trait("RegraNegocio", "RN-CON-04")]
public sealed class AtividadeOcorrenciasTests
{
    [Fact]
    public void Deve_gerar_apenas_base_sem_recorrencia()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));

        var intervalos = AtividadeOcorrencias.GerarIntervalos(atividade, null);

        var intervalo = Assert.Single(intervalos);
        Assert.Equal(inicio, intervalo.Inicio);
        Assert.Equal(inicio.AddHours(1), intervalo.Fim);
    }

    [Fact]
    public void Deve_gerar_ocorrencias_diarias_ate_a_data_fim()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));

        var intervalos = AtividadeOcorrencias.GerarIntervalos(
            atividade,
            TipoRecorrencia.Diaria,
            new DateTime(2025, 1, 3, 23, 59, 59, DateTimeKind.Utc));

        Assert.Equal(3, intervalos.Count);
        Assert.Equal(new DateTime(2025, 1, 3, 10, 0, 0, DateTimeKind.Utc), intervalos[2].Inicio);
    }

    [Fact]
    public void Deve_gerar_ocorrencias_semanais_ate_a_data_fim()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));

        var intervalos = AtividadeOcorrencias.GerarIntervalos(
            atividade,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 15, 23, 59, 59, DateTimeKind.Utc));

        Assert.Equal(3, intervalos.Count);
        Assert.Equal(new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc), intervalos[2].Inicio);
    }

    [Fact]
    public void Deve_filtrar_ocorrencias_pelo_periodo()
    {
        var inicio = new DateTime(2025, 1, 15, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Mensal,
            new DateTime(2025, 3, 15, 0, 0, 0, DateTimeKind.Utc));

        var ocorrencias = AtividadeOcorrencias.GerarDtoNoPeriodo(
            atividade,
            recorrencia,
            new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2025, 2, 28, 23, 59, 59, DateTimeKind.Utc));

        var ocorrencia = Assert.Single(ocorrencias);
        Assert.Equal(new DateTime(2025, 2, 15, 10, 0, 0, DateTimeKind.Utc), ocorrencia.DataInicio);
    }

    [Fact]
    public void Deve_retornar_vazio_para_recorrencia_inativa_em_dto()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));
        var recorrencia = new RecorrenciaAtividade(
            atividade.Id,
            TipoRecorrencia.Diaria,
            inicio.AddDays(2));
        recorrencia.Encerrar();

        var ocorrencias = AtividadeOcorrencias.GerarDtoNoPeriodo(
            atividade,
            recorrencia,
            DateTime.MinValue,
            DateTime.MaxValue);

        Assert.Empty(ocorrencias);
    }

    [Fact]
    public void Deve_ignorar_excecao_removida()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));
        var excecao = new AtividadeOcorrencia(atividade.Id, inicio);
        excecao.Remover();

        var intervalos = AtividadeOcorrencias.GerarIntervalosComExcecoes(
            atividade,
            null,
            new[] { excecao });

        Assert.Empty(intervalos);
    }

    [Fact]
    public void Deve_lancar_para_tipo_de_recorrencia_invalido()
    {
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var atividade = AtividadeFactory.CriarAtividade(Guid.NewGuid(), inicio, inicio.AddHours(1));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AtividadeOcorrencias.GerarIntervalos(
                atividade,
                (TipoRecorrencia)999,
                inicio.AddDays(1)));
    }

    [Fact]
    public void Deve_detectar_conflito_entre_ocorrencias_recorrentes()
    {
        var agendaId = Guid.NewGuid();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var candidata = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var existente = AtividadeFactory.CriarAtividade(
            agendaId,
            new DateTime(2025, 1, 15, 10, 30, 0, DateTimeKind.Utc),
            new DateTime(2025, 1, 15, 11, 30, 0, DateTimeKind.Utc));
        var recorrencia = new RecorrenciaAtividade(
            candidata.Id,
            TipoRecorrencia.Semanal,
            new DateTime(2025, 1, 31, 0, 0, 0, DateTimeKind.Utc));

        var candidatos = AtividadeOcorrencias.GerarIntervalos(candidata, recorrencia);
        var conflito = AtividadeOcorrencias.HaConflito(
            candidatos,
            new[] { existente },
            new Dictionary<Guid, RecorrenciaAtividade>(),
            new Dictionary<Guid, IReadOnlyCollection<AtividadeOcorrencia>>());

        Assert.True(conflito);
    }

    [Fact]
    public void Deve_ignorar_atividade_que_permite_conflito()
    {
        var agendaId = Guid.NewGuid();
        var inicio = new DateTime(2025, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        var candidata = AtividadeFactory.CriarAtividade(agendaId, inicio, inicio.AddHours(1));
        var existente = AtividadeFactory.CriarAtividade(
            agendaId,
            inicio,
            inicio.AddHours(1),
            permiteConflito: true);

        var conflito = AtividadeOcorrencias.HaConflito(
            new[] { new IntervaloOcorrencia(candidata.DataInicio, candidata.DataFim) },
            new[] { existente },
            new Dictionary<Guid, RecorrenciaAtividade>(),
            new Dictionary<Guid, IReadOnlyCollection<AtividadeOcorrencia>>());

        Assert.False(conflito);
    }
}
