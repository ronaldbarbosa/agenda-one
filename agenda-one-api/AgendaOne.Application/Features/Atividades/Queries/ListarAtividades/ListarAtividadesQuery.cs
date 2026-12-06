using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Enums;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;

public sealed record ListarAtividadesQuery(
    Guid AgendaId,
    StatusAtividade? Status,
    string? Titulo,
    DateTime? DataInicio,
    DateTime? DataFim,
    int Pagina = 1,
    int TamanhoPagina = 10) : IRequest<PagedResult<AtividadeDto>>;
