using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;

public sealed record RevogarCompartilhamentoCommand(Guid Id, string Email) : IRequest<Unit>;
