using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.RemoverAssinaturaPush;

public sealed record RemoverAssinaturaPushCommand(string Endpoint) : IRequest<Unit>;
