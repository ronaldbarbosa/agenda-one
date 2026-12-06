using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Commands.EncerrarRecorrencia;

public sealed class EncerrarRecorrenciaCommandHandler(
    IAtividadeRepository atividadeRepository,
    IAgendaRepository agendaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<EncerrarRecorrenciaCommand, Unit>
{
    public async Task<Unit> Handle(
        EncerrarRecorrenciaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterPorIdAsync(
            request.AtividadeId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");

        await ValidarPermissaoAsync(atividade, usuarioId, cancellationToken);

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken)
            ?? throw new KeyNotFoundException("Recorrência não encontrada.");

        recorrencia.Encerrar();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return Unit.Value;
    }

    private async Task ValidarPermissaoAsync(
        Atividade atividade,
        Guid usuarioId,
        CancellationToken cancellationToken)
    {
        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(
            atividade.AgendaId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode gerenciar a recorrência.");
        }

        if (!agenda.Ativo)
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }
    }
}
