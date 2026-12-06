using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class AtividadeTests
{
    private static readonly Guid AgendaId = Guid.NewGuid();
    private static readonly DateTime InicioBase = new(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc);

    private static Atividade CriarValida(
        DateTime? inicio = null,
        DateTime? fim = null,
        string titulo = "Atividade")
    {
        return new Atividade(
            AgendaId,
            titulo,
            "Descrição",
            inicio ?? InicioBase,
            fim ?? InicioBase.AddHours(1),
            false,
            30);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-05")]
    public void Deve_lancar_quando_agenda_vazia()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Atividade(Guid.Empty, "Atividade", null, InicioBase, InicioBase.AddHours(1), false, null));

        Assert.Equal("agendaId", excecao.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-ATI-01")]
    public void Deve_lancar_quando_titulo_invalido(string? titulo)
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Atividade(AgendaId, titulo!, null, InicioBase, InicioBase.AddHours(1), false, null));

        Assert.Equal("titulo", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-03")]
    public void Deve_lancar_quando_fim_igual_ao_inicio()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Atividade(AgendaId, "Atividade", null, InicioBase, InicioBase, false, null));

        Assert.Equal("dataFim", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-03")]
    public void Deve_lancar_quando_fim_anterior_ao_inicio()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Atividade(AgendaId, "Atividade", null, InicioBase, InicioBase.AddMinutes(-1), false, null));

        Assert.Equal("dataFim", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-NOT-02")]
    public void Deve_lancar_quando_antecedencia_negativa()
    {
        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Atividade(AgendaId, "Atividade", null, InicioBase, InicioBase.AddHours(1), false, -1));

        Assert.Equal("antecedenciaMinutos", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-01")]
    public void Deve_criar_atividade_com_dados_normalizados()
    {
        var atividade = new Atividade(
            AgendaId,
            "  Atividade  ",
            "  Descrição  ",
            InicioBase,
            InicioBase.AddHours(2),
            true,
            15);

        Assert.Equal(AgendaId, atividade.AgendaId);
        Assert.Equal("Atividade", atividade.Titulo);
        Assert.Equal("Descrição", atividade.Descricao);
        Assert.Equal(InicioBase, atividade.DataInicio);
        Assert.Equal(InicioBase.AddHours(2), atividade.DataFim);
        Assert.Equal(TimeSpan.FromHours(2), atividade.Duracao);
        Assert.True(atividade.PermiteConflito);
        Assert.Equal(15, atividade.AntecedenciaNotificacaoMinutos);
        Assert.Equal(StatusAtividade.Agendado, atividade.Status);
        Assert.Null(atividade.AtualizadoEm);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-ATI-01")]
    public void Deve_normalizar_descricao_em_branco_para_nulo(string? descricao)
    {
        var atividade = new Atividade(
            AgendaId, "Atividade", descricao, InicioBase, InicioBase.AddHours(1), false, null);

        Assert.Null(atividade.Descricao);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-NOT-02")]
    public void Deve_permitir_antecedencia_nula_ou_zero()
    {
        var semAntecedencia = new Atividade(
            AgendaId, "Atividade", null, InicioBase, InicioBase.AddHours(1), false, null);
        var zero = new Atividade(
            AgendaId, "Atividade", null, InicioBase, InicioBase.AddHours(1), false, 0);

        Assert.Null(semAntecedencia.AntecedenciaNotificacaoMinutos);
        Assert.Equal(0, zero.AntecedenciaNotificacaoMinutos);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-01")]
    public void Deve_atualizar_atividade()
    {
        var atividade = CriarValida();
        var novaDataFim = InicioBase.AddHours(3);

        atividade.Atualizar(
            "  Atualizada  ",
            "  Nova descrição  ",
            InicioBase.AddMinutes(30),
            novaDataFim,
            true,
            null);

        Assert.Equal("Atualizada", atividade.Titulo);
        Assert.Equal("Nova descrição", atividade.Descricao);
        Assert.Equal(InicioBase.AddMinutes(30), atividade.DataInicio);
        Assert.Equal(novaDataFim, atividade.DataFim);
        Assert.True(atividade.PermiteConflito);
        Assert.Null(atividade.AntecedenciaNotificacaoMinutos);
        Assert.NotNull(atividade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-01")]
    public void Nao_deve_atualizar_atividade_com_titulo_invalido()
    {
        var atividade = CriarValida();
        var tituloOriginal = atividade.Titulo;

        var excecao = Assert.Throws<ArgumentException>(() =>
            atividade.Atualizar(" ", null, InicioBase.AddMinutes(30), InicioBase.AddHours(2), false, null));

        Assert.Equal("titulo", excecao.ParamName);
        Assert.Equal(tituloOriginal, atividade.Titulo);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-03")]
    public void Nao_deve_alterar_periodo_quando_atualizacao_invalida()
    {
        var atividade = CriarValida();
        var inicioOriginal = atividade.DataInicio;
        var fimOriginal = atividade.DataFim;

        var excecao = Assert.Throws<ArgumentException>(() =>
            atividade.Atualizar("Atividade", null, InicioBase.AddHours(2), InicioBase, false, null));

        Assert.Equal("dataFim", excecao.ParamName);
        Assert.Equal(inicioOriginal, atividade.DataInicio);
        Assert.Equal(fimOriginal, atividade.DataFim);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-NOT-02")]
    public void Nao_deve_alterar_antecedencia_quando_atualizacao_invalida()
    {
        var atividade = CriarValida();
        var antecedenciaOriginal = atividade.AntecedenciaNotificacaoMinutos;

        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            atividade.Atualizar("Atividade", null, InicioBase, InicioBase.AddHours(1), false, -1));

        Assert.Equal("antecedenciaMinutos", excecao.ParamName);
        Assert.Equal(antecedenciaOriginal, atividade.AntecedenciaNotificacaoMinutos);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Deve_confirmar_atividade_agendada()
    {
        var atividade = CriarValida();

        atividade.Confirmar();

        Assert.Equal(StatusAtividade.Confirmado, atividade.Status);
        Assert.NotNull(atividade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Nao_deve_confirmar_atividade_que_nao_esta_agendada()
    {
        var atividade = CriarValida();
        atividade.Confirmar();

        Assert.Throws<InvalidOperationException>(atividade.Confirmar);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Deve_concluir_atividade_confirmada()
    {
        var atividade = CriarValida();
        atividade.Confirmar();

        atividade.Concluir();

        Assert.Equal(StatusAtividade.Concluido, atividade.Status);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Nao_deve_concluir_atividade_agendada()
    {
        var atividade = CriarValida();

        Assert.Throws<InvalidOperationException>(atividade.Concluir);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Deve_cancelar_atividade_agendada()
    {
        var atividade = CriarValida();

        atividade.Cancelar();

        Assert.Equal(StatusAtividade.Cancelado, atividade.Status);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Deve_cancelar_atividade_confirmada()
    {
        var atividade = CriarValida();
        atividade.Confirmar();

        atividade.Cancelar();

        Assert.Equal(StatusAtividade.Cancelado, atividade.Status);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Nao_deve_cancelar_atividade_cancelada()
    {
        var atividade = CriarValida();
        atividade.Cancelar();

        Assert.Throws<InvalidOperationException>(atividade.Cancelar);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-ATI-06")]
    public void Nao_deve_cancelar_atividade_concluida()
    {
        var atividade = CriarValida();
        atividade.Confirmar();
        atividade.Concluir();

        Assert.Throws<InvalidOperationException>(atividade.Cancelar);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-01")]
    public void Deve_identificar_sobreposicao_parcial()
    {
        var atividade = CriarValida(InicioBase, InicioBase.AddHours(1));
        var outra = CriarValida(InicioBase.AddMinutes(30), InicioBase.AddMinutes(90));

        Assert.True(atividade.Sobrepoe(outra));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-01")]
    public void Deve_identificar_sobreposicao_quando_uma_contem_a_outra()
    {
        var atividade = CriarValida(InicioBase, InicioBase.AddHours(2));
        var outra = CriarValida(InicioBase.AddMinutes(30), InicioBase.AddMinutes(90));

        Assert.True(atividade.Sobrepoe(outra));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-01")]
    public void Nao_deve_identificar_sobreposicao_quando_adjacentes()
    {
        var atividade = CriarValida(InicioBase, InicioBase.AddHours(1));
        var outra = CriarValida(InicioBase.AddHours(1), InicioBase.AddHours(2));

        Assert.False(atividade.Sobrepoe(outra));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-01")]
    public void Nao_deve_identificar_sobreposicao_quando_disjuntas()
    {
        var atividade = CriarValida(InicioBase, InicioBase.AddHours(1));
        var outra = CriarValida(InicioBase.AddHours(2), InicioBase.AddHours(3));

        Assert.False(atividade.Sobrepoe(outra));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-CON-01")]
    public void Deve_lancar_ao_verificar_sobreposicao_com_nulo()
    {
        var atividade = CriarValida();

        Assert.Throws<ArgumentNullException>(() => atividade.Sobrepoe(null!));
    }
}
