using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Queries.ObterAgenda;

public sealed class ObterAgendaQueryHandler(
    IAgendaRepository agendaRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ObterAgendaQuery, AgendaDto>
{
    public async Task<AgendaDto> Handle(
        ObterAgendaQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterPorIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        var possuiAcesso = await agendaRepository.PossuiAcessoAsync(
            agenda.Id,
            usuarioId,
            cancellationToken);

        if (!possuiAcesso)
        {
            throw new KeyNotFoundException("Agenda não encontrada.");
        }

        return agenda.ParaDto();
    }
}
