using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ListarCompartilhamentosAgenda;

public sealed record ListarCompartilhamentosAgendaQuery(Guid AgendaId)
    : IRequest<IReadOnlyList<AgendaCompartilhamentoDetalheDto>>;
