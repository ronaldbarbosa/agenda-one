using AgendaOne.Infrastructure.Persistence;
using AgendaOne.Infrastructure.Services;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Api.Servicos;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using Xunit;

namespace AgendaOne.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<AgendaOneApiFixture>
{
    public const string Name = "API";
}

public sealed class AgendaOneApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("agendaone")
        .WithUsername("agendaone")
        .WithPassword("agenda1")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IConsultaFeriados>();
                    services.AddSingleton<IConsultaFeriados, ConsultaFeriadosFake>();
                    services.RemoveAll<INotificacoesPushSender>();
                    var pushSender = new NotificacoesPushSenderFake();
                    services.AddSingleton(pushSender);
                    services.AddSingleton<INotificacoesPushSender>(pushSender);
                    services.Configure<NotificacoesPushOptions>(options =>
                    {
                        options.ChavePublica = "chave-publica-teste";
                        options.ChavePrivada = "chave-privada-teste";
                    });
                    foreach (var hostedService in services
                                 .Where(descriptor => descriptor.ServiceType == typeof(IHostedService) &&
                                     descriptor.ImplementationType == typeof(NotificacoesPushBackgroundService))
                                 .ToArray())
                    {
                        services.Remove(hostedService);
                    }
                });
            });

        using (var scope = Factory.Services.CreateScope())
        {
            var contexto = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await contexto.Database.MigrateAsync();
        }

        Client = Factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        await _postgres.DisposeAsync();

        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", null);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", null);
    }
}

internal sealed class ConsultaFeriadosFake : IConsultaFeriados
{
    public Task<bool> EhFeriadoNacionalAsync(DateOnly data, CancellationToken cancellationToken)
        => Task.FromResult(false);

    public Task<IReadOnlyList<FeriadoNacional>> ListarNacionaisAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        CancellationToken cancellationToken)
        => Task.FromResult<IReadOnlyList<FeriadoNacional>>(Array.Empty<FeriadoNacional>());
}
