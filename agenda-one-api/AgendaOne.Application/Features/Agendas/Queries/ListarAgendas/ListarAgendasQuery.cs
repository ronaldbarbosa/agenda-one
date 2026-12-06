using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ListarAgendas;

public sealed record ListarAgendasQuery(
    string? Titulo,
    bool? Ativo,
    int Pagina = 1,
    int TamanhoPagina = 10) : IRequest<PagedResult<AgendaDto>>;
