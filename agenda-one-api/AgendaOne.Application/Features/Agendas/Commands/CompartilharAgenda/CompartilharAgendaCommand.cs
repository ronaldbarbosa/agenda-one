using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.CompartilharAgenda;

public sealed record CompartilharAgendaCommand(Guid Id, string Email)
    : IRequest<AgendaCompartilhamentoDto>;
