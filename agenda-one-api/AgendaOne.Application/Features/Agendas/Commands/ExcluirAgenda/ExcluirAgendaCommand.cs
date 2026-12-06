using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.ExcluirAgenda;

public sealed record ExcluirAgendaCommand(Guid Id) : IRequest<Unit>;
