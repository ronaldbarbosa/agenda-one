using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AgendaOne.UnitTests.Infrastructure;

public sealed class ConfiguracaoPersistenciaTests
{
    private const string ConnectionString =
        "Host=localhost;Database=agendaone_testes;Username=teste;Password=teste";

    private static AppDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-03")]
    public void Deve_configurar_email_unico_no_modelo()
    {
        using var contexto = CriarContexto();

        var entidade = contexto.Model.FindEntityType(typeof(Usuario));

        Assert.NotNull(entidade);

        var indiceEmail = entidade.GetIndexes()
            .Single(indice =>
                indice.Properties.Count == 1 &&
                indice.Properties[0].Name == nameof(Usuario.Email));

        Assert.True(indiceEmail.IsUnique);
    }

    [Fact]
    [Trait("RegraNegocio", "RN-USU-03")]
    public void Deve_configurar_require_unique_email_no_identity()
    {
        var servicos = new ServiceCollection();
        servicos.AddInfrastructure(ConnectionString);

        using var provedor = servicos.BuildServiceProvider();
        var opcoes = provedor.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.True(opcoes.User.RequireUniqueEmail);
    }
}
