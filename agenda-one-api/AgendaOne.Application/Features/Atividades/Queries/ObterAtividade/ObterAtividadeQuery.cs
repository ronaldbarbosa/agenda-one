using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;

public sealed record ObterAtividadeQuery(
    Guid Id,
    DateTime? DataInicio = null,
    DateTime? DataFim = null) : IRequest<AtividadeDto>;
