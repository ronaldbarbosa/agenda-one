using AgendaOne.Domain.Entities;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class AgendaTests
{
    private static Agenda CriarValida()
    {
        return new Agenda(
            Guid.NewGuid(),
            "Agenda Pessoal",
            "Descrição",
            true,
            TimeSpan.FromMinutes(15),
            TimeSpan.FromHours(2));
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-02")]
    public void Deve_lancar_quando_usuario_vazio()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Agenda(Guid.Empty, "Agenda", null, false, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2)));

        Assert.Equal("usuarioId", excecao.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-AGE-01")]
    public void Deve_lancar_quando_titulo_invalido(string? titulo)
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new Agenda(Guid.NewGuid(), titulo!, null, false, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2)));

        Assert.Equal("titulo", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Deve_lancar_quando_duracao_minima_nao_positiva()
    {
        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Agenda(Guid.NewGuid(), "Agenda", null, false, TimeSpan.Zero, TimeSpan.FromHours(2)));

        Assert.Equal("duracaoMinimaAtividade", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Deve_lancar_quando_duracao_maxima_nao_positiva()
    {
        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Agenda(Guid.NewGuid(), "Agenda", null, false, TimeSpan.FromMinutes(15), TimeSpan.Zero));

        Assert.Equal("duracaoMaximaAtividade", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Deve_lancar_quando_duracao_maxima_menor_que_minima()
    {
        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Agenda(Guid.NewGuid(), "Agenda", null, false, TimeSpan.FromHours(2), TimeSpan.FromHours(1)));

        Assert.Equal("duracaoMaximaAtividade", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-01")]
    public void Deve_criar_agenda_com_dados_normalizados()
    {
        var usuarioId = Guid.NewGuid();

        var agenda = new Agenda(
            usuarioId,
            "  Agenda Pessoal  ",
            "  Descrição  ",
            true,
            TimeSpan.FromMinutes(15),
            TimeSpan.FromHours(2));

        Assert.Equal(usuarioId, agenda.UsuarioId);
        Assert.Equal("Agenda Pessoal", agenda.Titulo);
        Assert.Equal("Descrição", agenda.Descricao);
        Assert.True(agenda.PermiteFeriados);
        Assert.Equal(TimeSpan.FromMinutes(15), agenda.DuracaoMinimaAtividade);
        Assert.Equal(TimeSpan.FromHours(2), agenda.DuracaoMaximaAtividade);
        Assert.True(agenda.Ativo);
        Assert.Null(agenda.AtualizadoEm);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [Trait("RegraNegocio", "RN-AGE-01")]
    public void Deve_normalizar_descricao_em_branco_para_nulo(string? descricao)
    {
        var agenda = new Agenda(
            Guid.NewGuid(), "Agenda", descricao, false, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2));

        Assert.Null(agenda.Descricao);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-01")]
    public void Deve_atualizar_agenda()
    {
        var agenda = CriarValida();

        agenda.Atualizar(
            "  Agenda Atualizada  ",
            "  Nova descrição  ",
            false,
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(3));

        Assert.Equal("Agenda Atualizada", agenda.Titulo);
        Assert.Equal("Nova descrição", agenda.Descricao);
        Assert.False(agenda.PermiteFeriados);
        Assert.Equal(TimeSpan.FromMinutes(30), agenda.DuracaoMinimaAtividade);
        Assert.Equal(TimeSpan.FromHours(3), agenda.DuracaoMaximaAtividade);
        Assert.NotNull(agenda.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-01")]
    public void Nao_deve_atualizar_agenda_com_titulo_invalido()
    {
        var agenda = CriarValida();
        var tituloOriginal = agenda.Titulo;

        var excecao = Assert.Throws<ArgumentException>(() =>
            agenda.Atualizar(" ", null, false, TimeSpan.FromMinutes(30), TimeSpan.FromHours(3)));

        Assert.Equal("titulo", excecao.ParamName);
        Assert.Equal(tituloOriginal, agenda.Titulo);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Nao_deve_alterar_duracoes_quando_atualizacao_invalida()
    {
        var agenda = CriarValida();
        var minimaOriginal = agenda.DuracaoMinimaAtividade;
        var maximaOriginal = agenda.DuracaoMaximaAtividade;

        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            agenda.Atualizar("Agenda", null, false, TimeSpan.Zero, TimeSpan.FromHours(3)));

        Assert.Equal("duracaoMinimaAtividade", excecao.ParamName);
        Assert.Equal(minimaOriginal, agenda.DuracaoMinimaAtividade);
        Assert.Equal(maximaOriginal, agenda.DuracaoMaximaAtividade);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-05")]
    public void Deve_voltar_a_receber_atividades_apos_reativacao()
    {
        var agenda = CriarValida();
        agenda.Inativar();

        agenda.Ativar();

        Assert.True(agenda.Ativo);
        Assert.True(agenda.PodeReceberAtividades());
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-05")]
    public void Deve_poder_receber_atividades_quando_ativa_e_nao_excluida()
    {
        var agenda = CriarValida();

        Assert.True(agenda.PodeReceberAtividades());
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-05")]
    public void Nao_deve_poder_receber_atividades_quando_inativa()
    {
        var agenda = CriarValida();

        agenda.Inativar();

        Assert.False(agenda.PodeReceberAtividades());
    }

    [Fact]
    [Trait("RegraNegocio", "RN-AGE-05")]
    public void Nao_deve_poder_receber_atividades_quando_excluida()
    {
        var agenda = CriarValida();

        agenda.Excluir();

        Assert.False(agenda.PodeReceberAtividades());
    }

    [Theory]
    [InlineData(15)]
    [InlineData(60)]
    [InlineData(120)]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Deve_aceitar_duracao_dentro_dos_limites(int minutos)
    {
        var agenda = CriarValida();

        agenda.ValidarDuracao(TimeSpan.FromMinutes(minutos));
    }

    [Theory]
    [InlineData(14)]
    [InlineData(121)]
    [Trait("RegraNegocio", "RN-AGE-03")]
    public void Deve_lancar_quando_duracao_fora_dos_limites(int minutos)
    {
        var agenda = CriarValida();

        var excecao = Assert.Throws<ArgumentOutOfRangeException>(() =>
            agenda.ValidarDuracao(TimeSpan.FromMinutes(minutos)));

        Assert.Equal("duracao", excecao.ParamName);
    }
}
