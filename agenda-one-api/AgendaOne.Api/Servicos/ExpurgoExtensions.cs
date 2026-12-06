using Microsoft.Extensions.Options;

namespace AgendaOne.Api.Servicos;

public static class ExpurgoExtensions
{
    public static IServiceCollection AddExpurgo(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services
            .AddOptions<ExpurgoOptions>()
            .Bind(configuration.GetSection(ExpurgoOptions.Secao))
            .Validate(
                options => options.RetencaoDias >= 0,
                "Expurgo:RetencaoDias deve ser maior ou igual a zero.")
            .Validate(
                options => options.IntervaloHoras > 0,
                "Expurgo:IntervaloHoras deve ser maior que zero.")
            .Validate(
                options => options.TamanhoLote > 0,
                "Expurgo:TamanhoLote deve ser maior que zero.")
            .ValidateOnStart();

        services.AddHostedService<ExpurgoBackgroundService>();

        return services;
    }
}
