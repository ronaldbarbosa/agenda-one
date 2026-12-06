using AgendaOne.Domain.Common;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Common;

public sealed class EntidadeBaseTests
{
    private sealed class EntidadeDeTeste : EntidadeBase
    {
        public void DefinirAtualizadoEm(DateTime? valor) => AtualizadoEm = valor;

        public void DefinirExcluidoEm(DateTime? valor) => ExcluidoEm = valor;
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-03")]
    public void Deve_iniciar_com_valores_padrao()
    {
        var entidade = new EntidadeDeTeste();

        Assert.NotEqual(Guid.Empty, entidade.Id);
        Assert.True(entidade.CriadoEm <= DateTime.UtcNow);
        Assert.Null(entidade.AtualizadoEm);
        Assert.False(entidade.FoiExcluido);
        Assert.Null(entidade.ExcluidoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-03")]
    public void Deve_marcar_como_excluido_ao_excluir()
    {
        var entidade = new EntidadeDeTeste();

        entidade.Excluir();

        Assert.True(entidade.FoiExcluido);
        Assert.NotNull(entidade.ExcluidoEm);
        Assert.NotNull(entidade.AtualizadoEm);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-GER-03")]
    public void Nao_deve_alterar_datas_ao_excluir_duas_vezes()
    {
        var entidade = new EntidadeDeTeste();
        entidade.Excluir();

        var excluidoEm = DateTime.UtcNow.AddDays(-1);
        entidade.DefinirExcluidoEm(excluidoEm);
        entidade.DefinirAtualizadoEm(null);

        entidade.Excluir();

        Assert.Equal(excluidoEm, entidade.ExcluidoEm);
        Assert.Null(entidade.AtualizadoEm);
    }
}
