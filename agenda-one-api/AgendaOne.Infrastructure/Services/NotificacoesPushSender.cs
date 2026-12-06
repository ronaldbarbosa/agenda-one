using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Domain.Entities;
using Microsoft.Extensions.Options;
using WebPush;

namespace AgendaOne.Infrastructure.Services;

public sealed class NotificacoesPushSender(IOptions<NotificacoesPushOptions> options)
    : INotificacoesPushSender
{
    public async Task<ResultadoEnvioPush> EnviarAsync(
        AssinaturaPush assinatura,
        string payload,
        CancellationToken cancellationToken = default)
    {
        var subscription = new PushSubscription(
            assinatura.Endpoint,
            assinatura.ChavePublica,
            assinatura.ChaveAutenticacao);
        var vapid = new VapidDetails(
            options.Value.Assunto,
            options.Value.ChavePublica,
            options.Value.ChavePrivada);

        try
        {
            await new WebPushClient()
                .SendNotificationAsync(subscription, payload, vapid)
                .WaitAsync(cancellationToken);
            return ResultadoEnvioPush.Enviado;
        }
        catch (WebPushException ex) when ((int)ex.StatusCode is 404 or 410)
        {
            return ResultadoEnvioPush.AssinaturaExpirada;
        }
    }
}
