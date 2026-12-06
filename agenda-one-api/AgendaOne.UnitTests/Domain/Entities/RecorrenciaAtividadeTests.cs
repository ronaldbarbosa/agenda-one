using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class RecorrenciaAtividadeTests
{
    private static RecorrenciaAtividade CriarValida()
    {
        return new RecorrenciaAtividade(
            Guid.NewGuid(),
            TipoRecorrencia.Semanal,
            DateTime.UtcNow.AddMonths(1));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Deve_lancar_quando_atividade_vazia()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new RecorrenciaAtividade(Guid.Empty, TipoRecorrencia.Diaria, DateTime.UtcNow.AddDays(1)));

        Assert.Equal("atividadeId", excecao.ParamName);
    }

    [Theory]
    [InlineData((TipoRecorrencia)0)]
    [InlineData((TipoRecorrencia)99)]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Deve_lancar_quando_tipo_invalido(TipoRecorrencia tipo)
    {
        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RecorrenciaAtividade(Guid.NewGuid(), tipo, DateTime.UtcNow.AddDays(1)));

        Assert.Equal("tipoRecorrencia", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Deve_lancar_quando_data_fim_padrao()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new RecorrenciaAtividade(Guid.NewGuid(), TipoRecorrencia.Diaria, default));

        Assert.Equal("dataFim", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Deve_criar_recorrencia_com_dados_informados()
    {
        var atividadeId = Guid.NewGuid();
        var dataFim = DateTime.UtcNow.AddDays(30);

        var recorrencia = new RecorrenciaAtividade(atividadeId, TipoRecorrencia.Mensal, dataFim);

        Assert.Equal(atividadeId, recorrencia.AtividadeId);
        Assert.Equal(TipoRecorrencia.Mensal, recorrencia.TipoRecorrencia);
        Assert.Equal(dataFim, recorrencia.DataFim);
        Assert.True(recorrencia.Ativo);
        Assert.Null(recorrencia.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Deve_atualizar_recorrencia()
    {
        var recorrencia = CriarValida();
        var novaDataFim = DateTime.UtcNow.AddMonths(2);

        recorrencia.Atualizar(TipoRecorrencia.Quinzenal, novaDataFim);

        Assert.Equal(TipoRecorrencia.Quinzenal, recorrencia.TipoRecorrencia);
        Assert.Equal(novaDataFim, recorrencia.DataFim);
        Assert.NotNull(recorrencia.AtualizadoEm);
    }

    [Theory]
    [Trait("RegraNegocio", "RN-REC-01")]
    [InlineData((TipoRecorrencia)0)]
    [InlineData((TipoRecorrencia)99)]
    public void Nao_deve_alterar_tipo_quando_atualizacao_invalida(TipoRecorrencia tipo)
    {
        var recorrencia = CriarValida();
        var tipoOriginal = recorrencia.TipoRecorrencia;
        var dataFimOriginal = recorrencia.DataFim;

        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            recorrencia.Atualizar(tipo, DateTime.UtcNow.AddMonths(2)));

        Assert.Equal("tipoRecorrencia", excecao.ParamName);
        Assert.Equal(tipoOriginal, recorrencia.TipoRecorrencia);
        Assert.Equal(dataFimOriginal, recorrencia.DataFim);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-01")]
    public void Nao_deve_alterar_data_fim_quando_atualizacao_invalida()
    {
        var recorrencia = CriarValida();
        var dataFimOriginal = recorrencia.DataFim;

        var excecao = Assert.Throws<ArgumentException>(() =>
            recorrencia.Atualizar(TipoRecorrencia.Quinzenal, default));

        Assert.Equal("dataFim", excecao.ParamName);
        Assert.Equal(dataFimOriginal, recorrencia.DataFim);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-REC-03")]
    public void Deve_encerrar_recorrencia()
    {
        var recorrencia = CriarValida();

        recorrencia.Encerrar();

        Assert.False(recorrencia.Ativo);
        Assert.NotNull(recorrencia.AtualizadoEm);
    }
}
