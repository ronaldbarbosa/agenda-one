using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Commands.CriarRecorrencia;

public sealed class CriarRecorrenciaCommandHandler(
    IAtividadeRepository atividadeRepository,
    IAgendaRepository agendaRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IConsultaFeriados consultaFeriados)
    : IRequestHandler<CriarRecorrenciaCommand, RecorrenciaDto>
{
    public async Task<RecorrenciaDto> Handle(
        CriarRecorrenciaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterPorIdAsync(
            request.AtividadeId,
            cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");

        var agenda = await ValidarPermissaoAsync(atividade, usuarioId, cancellationToken);

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken);

        if (recorrencia is not null && recorrencia.Ativo)
        {
            throw new InvalidOperationException("Atividade já possui recorrência ativa.");
        }

        var candidatosFeriado = AtividadeOcorrencias.GerarIntervalos(
            atividade,
            request.TipoRecorrencia,
            request.DataFim);
        var resultadoFeriados = await AtividadeFeriados.SepararAsync(
            consultaFeriados,
            agenda.PermiteFeriados,
            candidatosFeriado,
            cancellationToken);

        if (!atividade.PermiteConflito)
        {
            var existeConflito = await AtividadeConflito.ExisteAsync(
                atividadeRepository,
                recorrenciaRepository,
                ocorrenciaRepository,
                atividade.AgendaId,
                resultadoFeriados.Ativas,
                atividade.Id,
                cancellationToken);

            if (existeConflito)
            {
                throw new InvalidOperationException(
                    "Já existe atividade em conflito no horário informado.");
            }
        }

        await AtividadeFeriados.RegistrarIgnoradasAsync(
            ocorrenciaRepository,
            atividade.Id,
            resultadoFeriados.Ignoradas,
            cancellationToken);

        if (recorrencia is not null)
        {
            recorrencia.Atualizar(request.TipoRecorrencia, request.DataFim);
            recorrencia.Ativar();
        }
        else
        {
            recorrencia = new RecorrenciaAtividade(
                atividade.Id,
                request.TipoRecorrencia,
                request.DataFim);

            recorrenciaRepository.Adicionar(recorrencia);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return recorrencia.ParaDto();
    }

    private async Task<Agenda> ValidarPermissaoAsync(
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

        return agenda;
    }
}
