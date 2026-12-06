using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ExcluirAtividade;

public sealed class ExcluirAtividadeCommandHandler(
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ExcluirAtividadeCommand, Unit>
{
    public async Task<Unit> Handle(
        ExcluirAtividadeCommand request,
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
            throw new ForbiddenException("Somente o dono pode remover atividades.");
        }

        if (!agenda.PodeReceberAtividades())
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken);

        recorrencia?.Excluir();
        atividade.Excluir();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return Unit.Value;
    }
}
