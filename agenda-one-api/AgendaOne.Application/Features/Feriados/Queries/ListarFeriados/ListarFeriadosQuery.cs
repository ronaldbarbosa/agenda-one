using AgendaOne.Application.Abstractions.Services;
using MediatR;

namespace AgendaOne.Application.Features.Feriados.Queries.ListarFeriados;

public sealed record ListarFeriadosQuery(
    DateOnly DataInicio,
    DateOnly DataFim) : IRequest<IReadOnlyList<FeriadoNacional>>;
