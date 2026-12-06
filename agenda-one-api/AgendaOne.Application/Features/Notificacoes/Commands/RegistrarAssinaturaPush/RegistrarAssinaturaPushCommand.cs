using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.RegistrarAssinaturaPush;

public sealed record RegistrarAssinaturaPushCommand(
    string Endpoint,
    string ChavePublica,
    string ChaveAutenticacao) : IRequest<Unit>;
