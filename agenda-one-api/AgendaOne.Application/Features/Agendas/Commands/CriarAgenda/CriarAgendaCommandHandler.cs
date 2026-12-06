using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;

public sealed class CriarAgendaCommandHandler(
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<CriarAgendaCommand, AgendaDto>
{
    public async Task<AgendaDto> Handle(
        CriarAgendaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = new Agenda(
            usuarioId,
            request.Titulo,
            request.Descricao,
            request.PermiteFeriados,
            request.DuracaoMinimaAtividade,
            request.DuracaoMaximaAtividade,
            request.NotificarCompartilhados);

        agendaRepository.Adicionar(agenda);
        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return agenda.ParaDto();
    }
}
