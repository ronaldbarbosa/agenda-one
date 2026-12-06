using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Infrastructure.Identity;
using AgendaOne.Infrastructure.Persistence;
using AgendaOne.Infrastructure.Repositories;
using AgendaOne.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AgendaOne.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        IConfiguration? configuration = null)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services
            .AddIdentityCore<AppUser>(options => options.User.RequireUniqueEmail = true)
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAutenticacaoService, AutenticacaoService>();
        services.AddScoped<IExpurgadorDados, ExpurgadorDados>();

        services.Configure<InvertextoFeriadosOptions>(options =>
        {
            configuration?.GetSection(InvertextoFeriadosOptions.Secao).Bind(options);
        });
        services.Configure<NotificacoesPushOptions>(options =>
        {
            configuration?.GetSection(NotificacoesPushOptions.Secao).Bind(options);
        });
        services.AddMemoryCache();
        services.AddHttpClient<IConsultaFeriados, InvertextoFeriadosService>(client =>
        {
            client.BaseAddress = new Uri("https://api.invertexto.com/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        services.AddScoped<IAgendaRepository, AgendaRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IAgendaCompartilhamentoRepository, AgendaCompartilhamentoRepository>();
        services.AddScoped<IAtividadeRepository, AtividadeRepository>();
        services.AddScoped<IRecorrenciaAtividadeRepository, RecorrenciaAtividadeRepository>();
        services.AddScoped<IAtividadeOcorrenciaRepository, AtividadeOcorrenciaRepository>();
        services.AddScoped<IAssinaturaPushRepository, AssinaturaPushRepository>();
        services.AddScoped<INotificacaoPushEnviadaRepository, NotificacaoPushEnviadaRepository>();
        services.AddScoped<IExecucaoExclusiva, ExecucaoExclusivaPostgres>();
        services.AddScoped<INotificacoesPushSender, NotificacoesPushSender>();
        services.AddScoped<INotificacoesPushConfiguracao, NotificacoesPushConfiguracao>();

        return services;
    }

    public static IServiceCollection AddAutenticacaoJwt(
        this IServiceCollection services,
        JwtOptions jwtOptions)
    {
        services.AddSingleton(jwtOptions);
        services.AddScoped<ITokenService, JwtTokenService>();

        return services;
    }
}
