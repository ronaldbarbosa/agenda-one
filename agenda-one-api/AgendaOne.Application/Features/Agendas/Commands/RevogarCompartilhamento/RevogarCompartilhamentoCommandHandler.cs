using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;

public sealed class RevogarCompartilhamentoCommandHandler(
    IAgendaRepository agendaRepository,
    IUsuarioRepository usuarioRepository,
    IAgendaCompartilhamentoRepository compartilhamentoRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<RevogarCompartilhamentoCommand, Unit>
{
    public async Task<Unit> Handle(
        RevogarCompartilhamentoCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode revogar o compartilhamento.");
        }

        if (!agenda.Ativo)
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        var convidado = await usuarioRepository.ObterPorEmailAsync(request.Email.Trim(), cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        var compartilhamento = await compartilhamentoRepository.ObterAsync(
            agenda.Id,
            convidado.Id,
            cancellationToken)
            ?? throw new KeyNotFoundException("Compartilhamento não encontrado.");

        compartilhamento.Inativar();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return Unit.Value;
    }
}
