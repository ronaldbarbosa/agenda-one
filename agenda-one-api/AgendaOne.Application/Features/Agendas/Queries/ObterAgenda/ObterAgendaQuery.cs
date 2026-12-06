using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ObterAgenda;

public sealed record ObterAgendaQuery(Guid Id) : IRequest<AgendaDto>;
