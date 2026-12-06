using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Queries.ObterConfiguracaoNotificacoesPush;

public sealed record ObterConfiguracaoNotificacoesPushQuery
    : IRequest<ConfiguracaoNotificacoesPushDto>;
