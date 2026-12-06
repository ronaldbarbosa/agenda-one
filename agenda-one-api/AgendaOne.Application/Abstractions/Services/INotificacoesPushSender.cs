using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Services;

public enum ResultadoEnvioPush
{
    Enviado = 1,
    AssinaturaExpirada = 2
}

public interface INotificacoesPushSender
{
    Task<ResultadoEnvioPush> EnviarAsync(
        AssinaturaPush assinatura,
        string payload,
        CancellationToken cancellationToken = default);
}
