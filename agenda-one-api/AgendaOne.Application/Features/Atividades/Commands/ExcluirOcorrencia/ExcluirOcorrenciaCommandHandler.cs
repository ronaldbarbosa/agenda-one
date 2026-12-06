using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using AgendaOne.Application.Common;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ExcluirOcorrencia;

public sealed class ExcluirOcorrenciaCommandHandler(
    IAtividadeRepository atividadeRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ExcluirOcorrenciaCommand, Unit>
{
    public async Task<Unit> Handle(
        ExcluirOcorrenciaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");
        var atividade = await atividadeRepository.ObterParaAtualizacaoAsync(
            request.AtividadeId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");
        var agenda = await agendaRepository.ObterPorIdAsync(atividade.AgendaId, cancellationToken)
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
        if (recorrencia is null || !recorrencia.Ativo ||
            !AtividadeOcorrencias.GerarIntervalos(atividade, recorrencia)
                .Any(intervalo => intervalo.Inicio == request.DataInicioOriginal))
        {
            throw new KeyNotFoundException("Ocorrência recorrente não encontrada.");
        }

        var ocorrencia = await ocorrenciaRepository.ObterAsync(
            atividade.Id,
            request.DataInicioOriginal,
            cancellationToken);
        if (ocorrencia is null)
        {
            ocorrencia = new AtividadeOcorrencia(atividade.Id, request.DataInicioOriginal);
            ocorrenciaRepository.Adicionar(ocorrencia);
        }

        ocorrencia.Remover();
        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
        return Unit.Value;
    }
}
