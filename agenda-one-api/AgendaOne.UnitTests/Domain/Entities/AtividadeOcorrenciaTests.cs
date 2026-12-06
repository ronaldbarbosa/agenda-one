using AgendaOne.Domain.Entities;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class AtividadeOcorrenciaTests
{
    private static readonly Guid AtividadeId = Guid.NewGuid();
    private static readonly DateTime InicioOriginal = new(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Deve_lancar_quando_atividade_vazia()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new AtividadeOcorrencia(Guid.Empty, InicioOriginal));

        Assert.Equal("atividadeId", excecao.ParamName);
    }

    [Fact]
    public void Deve_lancar_quando_data_original_vazia()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new AtividadeOcorrencia(AtividadeId, default));

        Assert.Equal("dataInicioOriginal", excecao.ParamName);
    }

    [Fact]
    public void Deve_criar_ocorrencia_com_dados_informados()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        Assert.Equal(AtividadeId, ocorrencia.AtividadeId);
        Assert.Equal(InicioOriginal, ocorrencia.DataInicioOriginal);
        Assert.Null(ocorrencia.DataInicio);
        Assert.Null(ocorrencia.DataFim);
        Assert.Null(ocorrencia.Titulo);
        Assert.Null(ocorrencia.Descricao);
        Assert.Null(ocorrencia.PermiteConflito);
        Assert.Null(ocorrencia.AntecedenciaNotificacaoMinutos);
        Assert.False(ocorrencia.Removida);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Nao_deve_atualizar_com_titulo_invalido(string? titulo)
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        var excecao = Assert.Throws<ArgumentException>(() =>
            ocorrencia.Atualizar(
                titulo!,
                null,
                InicioOriginal,
                InicioOriginal.AddHours(1),
                false,
                null));

        Assert.Equal("titulo", excecao.ParamName);
    }

    [Fact]
    public void Nao_deve_atualizar_com_fim_anterior_ao_inicio()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        var excecao = Assert.Throws<ArgumentException>(() =>
            ocorrencia.Atualizar(
                "Reunião",
                null,
                InicioOriginal,
                InicioOriginal,
                false,
                null));

        Assert.Equal("dataFim", excecao.ParamName);
    }

    [Fact]
    public void Nao_deve_atualizar_com_antecedencia_negativa()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            ocorrencia.Atualizar(
                "Reunião",
                null,
                InicioOriginal,
                InicioOriginal.AddHours(1),
                false,
                -1));

        Assert.Equal("antecedenciaNotificacaoMinutos", excecao.ParamName);
    }

    [Fact]
    public void Deve_atualizar_ocorrencia_com_dados_normalizados()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);
        var novoInicio = InicioOriginal.AddDays(1);

        ocorrencia.Atualizar(
            "  Reunião  ",
            "  Planejamento  ",
            novoInicio,
            novoInicio.AddHours(2),
            true,
            15);

        Assert.Equal("Reunião", ocorrencia.Titulo);
        Assert.Equal("Planejamento", ocorrencia.Descricao);
        Assert.Equal(novoInicio, ocorrencia.DataInicio);
        Assert.Equal(novoInicio.AddHours(2), ocorrencia.DataFim);
        Assert.True(ocorrencia.PermiteConflito);
        Assert.Equal(15, ocorrencia.AntecedenciaNotificacaoMinutos);
        Assert.False(ocorrencia.Removida);
        Assert.NotNull(ocorrencia.AtualizadoEm);
    }

    [Fact]
    public void Deve_normalizar_descricao_em_branco_para_nulo()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        ocorrencia.Atualizar(
            "Reunião",
            " ",
            InicioOriginal,
            InicioOriginal.AddHours(1),
            false,
            null);

        Assert.Null(ocorrencia.Descricao);
    }

    [Fact]
    public void Deve_remover_ocorrencia_uma_unica_vez()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);

        ocorrencia.Remover();
        var atualizadoEm = ocorrencia.AtualizadoEm;
        ocorrencia.Remover();

        Assert.True(ocorrencia.Removida);
        Assert.Equal(atualizadoEm, ocorrencia.AtualizadoEm);
    }

    [Fact]
    public void Deve_limpar_alteracao_individual()
    {
        var ocorrencia = new AtividadeOcorrencia(AtividadeId, InicioOriginal);
        ocorrencia.Atualizar(
            "Reunião",
            "Planejamento",
            InicioOriginal,
            InicioOriginal.AddHours(1),
            true,
            15);
        ocorrencia.Remover();

        ocorrencia.LimparAlteracaoIndividual();

        Assert.Null(ocorrencia.DataInicio);
        Assert.Null(ocorrencia.DataFim);
        Assert.Null(ocorrencia.Titulo);
        Assert.Null(ocorrencia.Descricao);
        Assert.Null(ocorrencia.PermiteConflito);
        Assert.Null(ocorrencia.AntecedenciaNotificacaoMinutos);
        Assert.False(ocorrencia.Removida);
        Assert.NotNull(ocorrencia.AtualizadoEm);
    }
}
