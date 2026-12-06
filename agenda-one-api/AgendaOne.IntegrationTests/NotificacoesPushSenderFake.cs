using System.Collections.Concurrent;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Domain.Entities;

namespace AgendaOne.IntegrationTests;

internal sealed class NotificacoesPushSenderFake : INotificacoesPushSender
{
    private readonly ConcurrentQueue<EnvioPushRegistrado> _envios = new();

    public IReadOnlyCollection<EnvioPushRegistrado> Envios => _envios.ToArray();

    public Task<ResultadoEnvioPush> EnviarAsync(
        AssinaturaPush assinatura,
        string payload,
        CancellationToken cancellationToken = default)
    {
        _envios.Enqueue(new EnvioPushRegistrado(assinatura.UsuarioId, assinatura.Endpoint, payload));
        return Task.FromResult(ResultadoEnvioPush.Enviado);
    }
}

internal sealed record EnvioPushRegistrado(Guid UsuarioId, string Endpoint, string Payload);
