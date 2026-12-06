using AgendaOne.Domain.Entities;
using Xunit;

namespace AgendaOne.UnitTests.Domain.Entities;

public sealed class AgendaCompartilhamentoTests
{
    [Fact]
    [Trait("RegraNegocio", "RN-COM-01")]
    public void Deve_lancar_quando_agenda_vazia()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new AgendaCompartilhamento(Guid.Empty, Guid.NewGuid()));

        Assert.Equal("agendaId", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-COM-01")]
    public void Deve_lancar_quando_usuario_vazio()
    {
        var excecao = Assert.Throws<ArgumentException>(() =>
            new AgendaCompartilhamento(Guid.NewGuid(), Guid.Empty));

        Assert.Equal("usuarioId", excecao.ParamName);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-COM-01")]
    public void Deve_criar_compartilhamento_com_dados_informados()
    {
        var agendaId = Guid.NewGuid();
        var usuarioId = Guid.NewGuid();

        var compartilhamento = new AgendaCompartilhamento(agendaId, usuarioId);

        Assert.Equal(agendaId, compartilhamento.AgendaId);
        Assert.Equal(usuarioId, compartilhamento.UsuarioId);
        Assert.True(compartilhamento.Ativo);
        Assert.NotEqual(Guid.Empty, compartilhamento.Id);
    }

    [Fact]
    [Trait("RF", "RF16")]
    [Trait("RegraNegocio", "RN-COM-04")]
    public void Deve_revogar_compartilhamento()
    {
        var compartilhamento = new AgendaCompartilhamento(Guid.NewGuid(), Guid.NewGuid());

        compartilhamento.Inativar();

        Assert.False(compartilhamento.Ativo);
        Assert.NotNull(compartilhamento.AtualizadoEm);
    }
}
