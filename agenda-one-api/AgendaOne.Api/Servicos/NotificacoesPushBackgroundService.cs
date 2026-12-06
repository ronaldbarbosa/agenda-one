using AgendaOne.Application.Features.Notificacoes.Commands.ProcessarNotificacoesPush;
using AgendaOne.Infrastructure.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace AgendaOne.Api.Servicos;

public sealed class NotificacoesPushBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<NotificacoesPushOptions> options,
    ILogger<NotificacoesPushBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var intervalo = TimeSpan.FromSeconds(Math.Clamp(options.Value.IntervaloSegundos, 5, 300));
            if (options.Value.Habilitado)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    var resultado = await sender.Send(
                        new ProcessarNotificacoesPushCommand(),
                        stoppingToken);

                    if (resultado.Executado &&
                        (resultado.NotificacoesEnviadas > 0 ||
                         resultado.AssinaturasExpiradas > 0 ||
                         resultado.FalhasEnvio > 0))
                    {
                        logger.LogInformation(
                            "Ciclo de notificações push concluído: {NotificacoesEnviadas} enviadas; {AssinaturasExpiradas} assinaturas expiradas removidas; {FalhasEnvio} falhas de envio.",
                            resultado.NotificacoesEnviadas,
                            resultado.AssinaturasExpiradas,
                            resultado.FalhasEnvio);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Falha ao processar lembretes push.");
                }
            }

            await Task.Delay(intervalo, stoppingToken);
        }
    }
}
