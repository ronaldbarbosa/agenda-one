using AgendaOne.Application.Abstractions.Services;
using Microsoft.Extensions.Options;

namespace AgendaOne.Infrastructure.Services;

public sealed class NotificacoesPushConfiguracao(IOptions<NotificacoesPushOptions> options)
    : INotificacoesPushConfiguracao
{
    public bool Habilitado => options.Value.Habilitado;

    public string? ChavePublica => options.Value.Habilitado ? options.Value.ChavePublica : null;

    public int IntervaloSegundos => options.Value.IntervaloSegundos;
}
