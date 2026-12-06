using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.ProcessarNotificacoesPush;

public sealed record ProcessarNotificacoesPushCommand
    : IRequest<ResultadoProcessamentoNotificacoesPush>;

public sealed record ResultadoProcessamentoNotificacoesPush(
    int NotificacoesEnviadas,
    int AssinaturasExpiradas,
    int FalhasEnvio,
    bool Executado);
