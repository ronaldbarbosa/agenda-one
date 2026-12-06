using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ConcluirAtividade;

public sealed class ConcluirAtividadeCommandHandler(
    IAtividadeRepository atividadeRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ConcluirAtividadeCommand, AtividadeDto>
{
    public async Task<AtividadeDto> Handle(
        ConcluirAtividadeCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterParaAtualizacaoAsync(
            request.Id,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");

        var agenda = await agendaRepository.ObterPorIdAsync(
            atividade.AgendaId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode editar atividades.");
        }

        if (!agenda.PodeReceberAtividades())
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        atividade.Concluir();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return atividade.ParaDto();
    }
}
