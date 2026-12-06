using AgendaOne.Application.Abstractions.Services;
using MediatR;

namespace AgendaOne.Application.Features.Feriados.Queries.ListarFeriados;

public sealed class ListarFeriadosQueryHandler(IConsultaFeriados consultaFeriados)
    : IRequestHandler<ListarFeriadosQuery, IReadOnlyList<FeriadoNacional>>
{
    public Task<IReadOnlyList<FeriadoNacional>> Handle(
        ListarFeriadosQuery request,
        CancellationToken cancellationToken)
        => consultaFeriados.ListarNacionaisAsync(
            request.DataInicio,
            request.DataFim,
            cancellationToken);
}
