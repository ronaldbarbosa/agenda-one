using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ListarAgendas;

public sealed class ListarAgendasQueryHandler(
    IAgendaRepository agendaRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ListarAgendasQuery, PagedResult<AgendaDto>>
{
    public async Task<PagedResult<AgendaDto>> Handle(
        ListarAgendasQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var (itens, total) = await agendaRepository.ListarAsync(
            usuarioId,
            request.Titulo,
            request.Ativo,
            request.Pagina,
            request.TamanhoPagina,
            cancellationToken);

        var dtos = itens.Select(agenda => agenda.ParaDto()).ToList();

        return new PagedResult<AgendaDto>(
            dtos,
            request.Pagina,
            request.TamanhoPagina,
            total);
    }
}
