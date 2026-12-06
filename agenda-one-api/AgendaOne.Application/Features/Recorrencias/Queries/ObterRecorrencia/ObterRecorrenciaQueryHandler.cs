using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Queries.ObterRecorrencia;

public sealed class ObterRecorrenciaQueryHandler(
    IAtividadeRepository atividadeRepository,
    IAgendaRepository agendaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ObterRecorrenciaQuery, RecorrenciaDto>
{
    public async Task<RecorrenciaDto> Handle(
        ObterRecorrenciaQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterPorIdAsync(
            request.AtividadeId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");
        var agenda = await agendaRepository.ObterPorIdAsync(atividade.AgendaId, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode consultar a recorrência.");
        }

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken)
            ?? throw new KeyNotFoundException("Recorrência não encontrada.");

        return recorrencia.ParaDto();
    }
}
