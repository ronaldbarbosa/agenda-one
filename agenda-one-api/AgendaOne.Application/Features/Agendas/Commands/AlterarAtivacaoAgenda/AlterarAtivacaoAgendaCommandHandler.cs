using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.AlterarAtivacaoAgenda;

public sealed class AlterarAtivacaoAgendaCommandHandler(
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<AlterarAtivacaoAgendaCommand, AgendaDto>
{
    public async Task<AgendaDto> Handle(
        AlterarAtivacaoAgendaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode alterar a ativação da agenda.");
        }

        if (request.Ativo)
        {
            agenda.Ativar();
        }
        else
        {
            agenda.Inativar();
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return agenda.ParaDto();
    }
}
