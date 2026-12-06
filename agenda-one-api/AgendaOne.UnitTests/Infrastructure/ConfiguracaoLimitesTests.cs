using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AgendaOne.UnitTests.Infrastructure;

[Trait("RegraNegocio", "RN-GER-04")]
public sealed class ConfiguracaoLimitesTests
{
    private const string ConnectionString =
        "Host=localhost;Database=agendaone_testes;Username=teste;Password=teste";

    [Fact]
    public void Deve_configurar_limites_de_usuario()
    {
        using var contexto = CriarContexto();

        AssertarLimite(contexto, typeof(Usuario), nameof(Usuario.Nome), 150);
        AssertarLimite(contexto, typeof(Usuario), nameof(Usuario.Email), 256);
    }

    [Fact]
    public void Deve_configurar_limites_de_agenda()
    {
        using var contexto = CriarContexto();

        AssertarLimite(contexto, typeof(Agenda), nameof(Agenda.Titulo), 150);
        AssertarLimite(contexto, typeof(Agenda), nameof(Agenda.Descricao), 1000);
    }

    [Fact]
    public void Deve_configurar_limites_de_atividade()
    {
        using var contexto = CriarContexto();

        AssertarLimite(contexto, typeof(Atividade), nameof(Atividade.Titulo), 150);
        AssertarLimite(contexto, typeof(Atividade), nameof(Atividade.Descricao), 1000);
    }

    private static AppDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    private static void AssertarLimite(
        AppDbContext contexto,
        Type tipo,
        string propriedade,
        int limiteEsperado)
    {
        var entidade = contexto.Model.FindEntityType(tipo);
        Assert.NotNull(entidade);

        var metadado = entidade.FindProperty(propriedade);
        Assert.NotNull(metadado);
        Assert.Equal(limiteEsperado, metadado.GetMaxLength());
    }
}
