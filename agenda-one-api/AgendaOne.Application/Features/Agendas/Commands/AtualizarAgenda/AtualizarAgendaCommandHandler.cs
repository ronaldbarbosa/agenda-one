using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;

public sealed class AtualizarAgendaCommandHandler(
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<AtualizarAgendaCommand, AgendaDto>
{
    public async Task<AgendaDto> Handle(
        AtualizarAgendaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode editar a agenda.");
        }

        if (!agenda.Ativo)
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        agenda.Atualizar(
            request.Titulo,
            request.Descricao,
            request.PermiteFeriados,
            request.DuracaoMinimaAtividade,
            request.DuracaoMaximaAtividade,
            request.NotificarCompartilhados);

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return agenda.ParaDto();
    }
}
