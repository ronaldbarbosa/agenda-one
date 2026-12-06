using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Queries.ObterConfiguracaoNotificacoesPush;

public sealed class ObterConfiguracaoNotificacoesPushQueryHandler(
    INotificacoesPushConfiguracao configuracao)
    : IRequestHandler<ObterConfiguracaoNotificacoesPushQuery, ConfiguracaoNotificacoesPushDto>
{
    public Task<ConfiguracaoNotificacoesPushDto> Handle(
        ObterConfiguracaoNotificacoesPushQuery request,
        CancellationToken cancellationToken)
        => Task.FromResult(new ConfiguracaoNotificacoesPushDto(
            configuracao.Habilitado,
            configuracao.ChavePublica));
}
