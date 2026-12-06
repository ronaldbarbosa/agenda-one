using AgendaOne.Domain.Common;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Common;

public sealed class EntidadeAtivaTests
{
    private sealed class EntidadeAtivaDeTeste : EntidadeAtiva
    {
        public void DefinirAtivo(bool valor) => Ativo = valor;

        public void DefinirAtualizadoEm(DateTime? valor) => AtualizadoEm = valor;
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-01")]
    public void Deve_iniciar_ativa()
    {
        var entidade = new EntidadeAtivaDeTeste();

        Assert.True(entidade.Ativo);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-01")]
    public void Deve_inativar_e_marcar_como_atualizada()
    {
        var entidade = new EntidadeAtivaDeTeste();

        entidade.Inativar();

        Assert.False(entidade.Ativo);
        Assert.NotNull(entidade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-01")]
    public void Nao_deve_atualizar_data_ao_inativar_duas_vezes()
    {
        var entidade = new EntidadeAtivaDeTeste();
        entidade.Inativar();
        entidade.DefinirAtualizadoEm(null);

        entidade.Inativar();

        Assert.False(entidade.Ativo);
        Assert.Null(entidade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-01")]
    public void Deve_ativar_e_marcar_como_atualizada()
    {
        var entidade = new EntidadeAtivaDeTeste();
        entidade.Inativar();
        entidade.DefinirAtualizadoEm(null);

        entidade.Ativar();

        Assert.True(entidade.Ativo);
        Assert.NotNull(entidade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-01")]
    public void Nao_deve_atualizar_data_ao_ativar_ja_ativa()
    {
        var entidade = new EntidadeAtivaDeTeste();

        entidade.Ativar();

        Assert.True(entidade.Ativo);
        Assert.Null(entidade.AtualizadoEm);
    }
}
