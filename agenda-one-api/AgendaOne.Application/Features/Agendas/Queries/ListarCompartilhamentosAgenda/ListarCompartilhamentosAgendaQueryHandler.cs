using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ListarCompartilhamentosAgenda;

public sealed class ListarCompartilhamentosAgendaQueryHandler(
    IAgendaRepository agendaRepository,
    IAgendaCompartilhamentoRepository compartilhamentoRepository,
    IUsuarioRepository usuarioRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ListarCompartilhamentosAgendaQuery, IReadOnlyList<AgendaCompartilhamentoDetalheDto>>
{
    public async Task<IReadOnlyList<AgendaCompartilhamentoDetalheDto>> Handle(
        ListarCompartilhamentosAgendaQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterPorIdAsync(request.AgendaId, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode consultar os compartilhamentos da agenda.");
        }

        var compartilhamentos = await compartilhamentoRepository.ListarPorAgendaAsync(
            agenda.Id,
            cancellationToken);
        var resultado = new List<AgendaCompartilhamentoDetalheDto>(compartilhamentos.Count);

        foreach (var compartilhamento in compartilhamentos)
        {
            var convidado = await usuarioRepository.ObterPorIdAsync(
                compartilhamento.UsuarioId,
                cancellationToken);
            if (convidado is null) continue;

            resultado.Add(new AgendaCompartilhamentoDetalheDto(
                compartilhamento.Id,
                compartilhamento.AgendaId,
                compartilhamento.UsuarioId,
                convidado.Email,
                compartilhamento.Ativo));
        }

        return resultado;
    }
}
